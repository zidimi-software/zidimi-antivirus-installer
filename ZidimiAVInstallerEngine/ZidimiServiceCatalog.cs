using System.Collections.Generic;

namespace ZidimiAVInstallerEngine;

/// <summary>
/// What a Windows service of Zidimi is called: the name in the service control manager, the
/// name a person reads, the executable that runs it and its log file. The service and the
/// installer both take their facts from here, so they can never drift apart.
/// </summary>
public sealed record ZidimiServiceInfo(
    string ServiceId,
    string DisplayName,
    string Description,
    string ExecutableName,
    string LogFileName)
{
    /// <summary>File name of the built executable, for example ZidimiAVShieldService.exe.</summary>
    public string ExeName => ExecutableName + ".exe";
}

/// <summary>Every service of the suite, in the order the installer registers them.</summary>
public static class ZidimiServiceCatalog
{
    public static ZidimiServiceInfo Shield { get; } = new ZidimiServiceInfo(
        "ZidimiAVShield",
        "ZidimiAV Shield",
        "Protection service: file scanning, ransomware guard, behaviour monitoring, camera and microphone use.",
        "ZidimiAVShieldService",
        "service.log");

    public static ZidimiServiceInfo Network { get; } = new ZidimiServiceInfo(
        "ZidimiAVNetwork",
        "ZidimiAV Network",
        "Network service: loopback proxy, filtering DNS, web block pages, root certificate.",
        "ZidimiAVNetworkService",
        "network.log");

    public static ZidimiServiceInfo Hips { get; } = new ZidimiServiceInfo(
        "ZidimiAVHips",
        "ZidimiAV HIPS",
        "HIPS service: process behaviour monitoring and blocking of dangerous actions.",
        "ZidimiAVHipsService",
        "hips.log");

    public static ZidimiServiceInfo Firewall { get; } = new ZidimiServiceInfo(
        "ZidimiAVFirewall",
        "Zidimi AV Firewall",
        "Firewall service: WFP-based application filtering, IP blocking, network monitoring and anomaly detection.",
        "ZidimiAVFirewallService",
        "firewall.log");

    public static IReadOnlyList<ZidimiServiceInfo> All { get; } = new[]
    {
        Shield,
        Network,
        Hips,
        Firewall
    };
}
