using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace NexSoundSwitch.Core;

internal enum MultiOutputStartOutcome
{
    Started,
    NoTargets,
    Failed,
}

internal readonly record struct MultiOutputStartResult(MultiOutputStartOutcome Outcome, int TargetCount = 0);

/// <summary>
/// Plays whatever goes to the default output device on additional devices at the same time.
/// WASAPI loopback capture of the default device feeds one renderer per selected device.
/// </summary>
internal sealed class MultiOutputEngine : IDisposable
{
    private const int RenderLatencyMilliseconds = 150;
    private static readonly TimeSpan BufferDuration = TimeSpan.FromMilliseconds(800);

    private readonly object _gate = new();
    private readonly List<MirrorTarget> _targets = new();

    private WasapiLoopbackCapture? _capture;
    private MMDevice? _captureDevice;
    private string? _captureDeviceId;
    private volatile bool _disposed;

    /// <summary>
    /// Raised when mirroring stops by itself because the named device disappeared.
    /// NAudio raises its callbacks on the context that created the streams, which is the UI thread.
    /// </summary>
    public event EventHandler<string>? Interrupted;

    public bool IsRunning
    {
        get
        {
            lock (_gate)
            {
                return _capture is not null;
            }
        }
    }

    public string? CaptureDeviceId
    {
        get
        {
            lock (_gate)
            {
                return _captureDeviceId;
            }
        }
    }

    public IReadOnlyList<string> TargetDeviceIds
    {
        get
        {
            lock (_gate)
            {
                return _targets.Select(target => target.DeviceId).ToArray();
            }
        }
    }

    public IReadOnlyList<string> TargetDeviceNames
    {
        get
        {
            lock (_gate)
            {
                return _targets.Select(target => target.DeviceName).ToArray();
            }
        }
    }

    /// <summary>
    /// Starts mirroring the default device's audio to <paramref name="targetDeviceIds"/>.
    /// The current default device is skipped: it already plays the sound being copied.
    /// </summary>
    public MultiOutputStartResult Start(IReadOnlyList<string> targetDeviceIds)
    {
        Stop();

        var wanted = targetDeviceIds
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (wanted.Length == 0)
        {
            return new MultiOutputStartResult(MultiOutputStartOutcome.NoTargets);
        }

        MMDeviceEnumerator? enumerator = null;
        MMDevice? captureDevice = null;
        WasapiLoopbackCapture? capture = null;
        var targets = new List<MirrorTarget>();

        try
        {
            enumerator = new MMDeviceEnumerator();
            captureDevice = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            var captureId = captureDevice.ID;
            var captureName = SafeName(captureDevice);

            capture = new WasapiLoopbackCapture(captureDevice);
            var format = capture.WaveFormat;

            foreach (var deviceId in wanted)
            {
                if (string.Equals(deviceId, captureId, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var target = TryCreateTarget(enumerator, deviceId, format);
                if (target is not null)
                {
                    targets.Add(target);
                }
            }

            if (targets.Count == 0)
            {
                capture.Dispose();
                capture = null;
                captureDevice.Dispose();
                captureDevice = null;
                return new MultiOutputStartResult(MultiOutputStartOutcome.NoTargets);
            }

            var sessionCapture = capture;
            sessionCapture.DataAvailable += (_, e) => Distribute(targets, e);
            sessionCapture.RecordingStopped += (_, e) => OnCaptureStopped(e, sessionCapture, captureName);

            foreach (var target in targets)
            {
                var sessionTarget = target;
                sessionTarget.Output.PlaybackStopped += (_, e) => OnTargetStopped(e, sessionTarget);
                sessionTarget.Output.Play();
            }

            sessionCapture.StartRecording();

            lock (_gate)
            {
                _capture = sessionCapture;
                _captureDevice = captureDevice;
                _captureDeviceId = captureId;
                _targets.Clear();
                _targets.AddRange(targets);
            }

            capture = null;
            captureDevice = null;

            return new MultiOutputStartResult(MultiOutputStartOutcome.Started, targets.Count);
        }
        catch (Exception ex) when (IsAudioException(ex))
        {
            Cleanup(capture, captureDevice, targets);
            return new MultiOutputStartResult(MultiOutputStartOutcome.Failed);
        }
        finally
        {
            enumerator?.Dispose();
        }
    }

    public void Stop()
    {
        WasapiLoopbackCapture? capture;
        MMDevice? captureDevice;
        List<MirrorTarget> targets;

        lock (_gate)
        {
            capture = _capture;
            captureDevice = _captureDevice;
            targets = _targets.ToList();
            _capture = null;
            _captureDevice = null;
            _captureDeviceId = null;
            _targets.Clear();
        }

        if (capture is null)
        {
            return;
        }

        Cleanup(capture, captureDevice, targets);
    }

    public void Dispose()
    {
        _disposed = true;
        Stop();
    }

    private static MirrorTarget? TryCreateTarget(MMDeviceEnumerator enumerator, string deviceId, WaveFormat format)
    {
        MMDevice? device = null;
        WasapiOut? output = null;

        try
        {
            device = enumerator.GetDevice(deviceId);
            if (device.State != DeviceState.Active)
            {
                device.Dispose();
                return null;
            }

            var buffer = new BufferedWaveProvider(format)
            {
                BufferDuration = BufferDuration,
                DiscardOnBufferOverflow = true,
            };

            output = new WasapiOut(device, AudioClientShareMode.Shared, useEventSync: false, RenderLatencyMilliseconds);
            output.Init(buffer);

            var target = new MirrorTarget(deviceId, SafeName(device), device, buffer, output);
            device = null;
            output = null;
            return target;
        }
        catch (Exception ex) when (IsAudioException(ex))
        {
            // A single unavailable device must not stop the others from mirroring.
            return null;
        }
        finally
        {
            output?.Dispose();
            device?.Dispose();
        }
    }

    private static void Distribute(IReadOnlyList<MirrorTarget> targets, WaveInEventArgs e)
    {
        if (e.BytesRecorded <= 0)
        {
            return;
        }

        for (var i = 0; i < targets.Count; i++)
        {
            try
            {
                targets[i].Buffer.AddSamples(e.Buffer, 0, e.BytesRecorded);
            }
            catch (Exception ex) when (ex is ObjectDisposedException or InvalidOperationException)
            {
                // Mirroring is being stopped on another thread.
            }
        }
    }

    private void OnTargetStopped(StoppedEventArgs e, MirrorTarget target)
    {
        if (e.Exception is null || _disposed)
        {
            return;
        }

        lock (_gate)
        {
            if (!_targets.Contains(target))
            {
                // A previous session; its devices are already gone.
                return;
            }
        }

        Stop();
        Interrupted?.Invoke(this, target.DeviceName);
    }

    private void OnCaptureStopped(StoppedEventArgs e, WasapiLoopbackCapture capture, string deviceName)
    {
        if (e.Exception is null || _disposed)
        {
            return;
        }

        lock (_gate)
        {
            if (!ReferenceEquals(_capture, capture))
            {
                return;
            }
        }

        Stop();
        Interrupted?.Invoke(this, deviceName);
    }

    private static void Cleanup(WasapiLoopbackCapture? capture, MMDevice? captureDevice, List<MirrorTarget> targets)
    {
        if (capture is not null)
        {
            try
            {
                // Disposing the capture stops it and waits for the capture thread, so no more
                // samples reach the renderers while they are being torn down.
                capture.Dispose();
            }
            catch (Exception ex) when (IsAudioException(ex))
            {
            }
        }

        foreach (var target in targets)
        {
            target.Dispose();
        }

        if (captureDevice is not null)
        {
            try
            {
                captureDevice.Dispose();
            }
            catch (Exception ex) when (IsAudioException(ex))
            {
            }
        }
    }

    private static string SafeName(MMDevice device)
    {
        try
        {
            return device.FriendlyName;
        }
        catch (COMException)
        {
            return string.Empty;
        }
    }

    private static bool IsAudioException(Exception ex) =>
        ex is COMException
            or InvalidOperationException
            or ArgumentException
            or NotSupportedException
            or UnauthorizedAccessException
            or ObjectDisposedException;

    private sealed class MirrorTarget : IDisposable
    {
        private readonly MMDevice _device;
        private readonly BufferedWaveProvider _buffer;

        public MirrorTarget(string deviceId, string deviceName, MMDevice device, BufferedWaveProvider buffer, WasapiOut output)
        {
            DeviceId = deviceId;
            DeviceName = deviceName;
            _device = device;
            _buffer = buffer;
            Output = output;
        }

        public string DeviceId { get; }

        public string DeviceName { get; }

        public BufferedWaveProvider Buffer => _buffer;

        public WasapiOut Output { get; }

        public void Dispose()
        {
            try
            {
                Output.Dispose();
            }
            catch (Exception ex) when (IsAudioException(ex))
            {
            }

            _buffer.ClearBuffer();

            try
            {
                _device.Dispose();
            }
            catch (Exception ex) when (IsAudioException(ex))
            {
            }
        }
    }
}
