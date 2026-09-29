namespace ChoskyDiag.Models;

public sealed record StreamingHealthReport(
    int GeneralScore,
    string GeneralState,
    int GamingStreamingScore,
    int EncoderScore,
    int UploadScore,
    int AudioDeviceScore,
    string Confidence,
    EncoderAssessment Encoder,
    IReadOnlyList<StreamingProfileAssessment> Profiles,
    StreamingSoftwareReport Software,
    StreamingDeviceSummary Devices,
    RecommendedStreamingSetup RecommendedSetup,
    IReadOnlyList<string> Strengths,
    IReadOnlyList<string> Limitations,
    IReadOnlyList<string> Risks);

public sealed record EncoderAssessment(
    string RecommendedEncoder,
    string Vendor,
    string GenerationHint,
    bool HasDedicatedEncoder,
    bool Av1Likely,
    IReadOnlyList<string> AvailableEncoders,
    string Notes);

public sealed record StreamingProfileAssessment(
    string Name,
    int Score,
    string Viability,
    string RecommendedEncoder,
    string TwitchBitrateKbps,
    string YouTubeBitrateKbps,
    string RequiredUploadMbps,
    IReadOnlyList<string> Limitations,
    IReadOnlyList<string> Risks);

public sealed record StreamingSoftwareReport(
    IReadOnlyList<string> Detected,
    bool ObsDetected,
    bool MultipleAudioMixers,
    string Notes);

public sealed record StreamingDeviceSummary(
    int VideoDevices,
    int AudioDevices,
    int CaptureDevices,
    int ControlDevices,
    int VirtualAudioDevices,
    int ProblemDevices,
    IReadOnlyList<string> NotableDevices,
    IReadOnlyList<string> Warnings);

public sealed record RecommendedStreamingSetup(
    string Resolution,
    string Encoder,
    string TwitchBitrateKbps,
    string YouTubeBitrateKbps,
    string Risk,
    IReadOnlyList<string> Notes);
