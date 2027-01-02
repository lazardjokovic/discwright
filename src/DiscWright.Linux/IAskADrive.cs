namespace DiscWright.Linux;

/// <summary>What is in a drive, as the system itself knows it.</summary>
public enum WhatIsIn
{
    /// <summary>The system would not say, or the drive would not.</summary>
    NobodyKnows,

    /// <summary>The tray is shut and empty.</summary>
    Nothing,

    /// <summary>The tray is out.</summary>
    TheTrayIsOpen,

    /// <summary>There is a disc, and the drive is not done reading it in.</summary>
    ADiscBeingRead,

    /// <summary>There is a disc.</summary>
    ADisc
}

/// <summary>
/// The few things asked of a drive directly and not through xorriso.
/// </summary>
/// <remarks>
/// <para>
/// <strong>xorriso pulls an open tray in when it is asked about the drive.</strong>
/// The drives are looked at again and again, so somebody putting a disc in
/// would have had the tray taken out from under their hand. This asks without
/// moving anything, and it takes no time, where xorriso takes two seconds.
/// </para>
/// <para>
/// It is an interface because a test needs a drive with an open tray, and no
/// test machine has one.
/// </para>
/// </remarks>
public interface IAskADrive
{
    /// <summary>What is in it, and the system's own reason where it will not say.</summary>
    (WhatIsIn Inside, string? Why) WhatIsInIt(string device);

    /// <summary>Pulls the tray in. False where the drive cannot, which is most slim ones.</summary>
    bool Shut(string device);

    /// <summary>Puts the disc out.</summary>
    bool Eject(string device);
}
