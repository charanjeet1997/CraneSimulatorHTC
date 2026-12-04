namespace PortOps
{
    public enum CraneType { STS, RTG }

    public enum SessionMode { Explore, Learn, Assessment }

    public enum AssistanceLevel { None, Guided, Full }

    /// <summary>Spreader pickup state machine: Free -> Aligned -> Contact -> Locking -> Locked -> Loaded -> SetDown -> Unlocking -> Free.</summary>
    public enum SpreaderState { Free, Aligned, Contact, Locking, Locked, Loaded, SetDown, Unlocking }

    public enum CraneAxisKind { Hoist, Trolley, Gantry }

    /// <summary>Why a hazardous command was denied. UI maps these to text; SessionRecorder logs them.</summary>
    public enum InterlockReason
    {
        None,
        EmergencyStopActive,
        NotAligned,
        NoContact,
        NotAllCornersLocked,
        LoadUnsupported,
        GantryDisabled,
        AxisLimit,
        NoJobActive,
        PowerOff,
        SpreaderTooLow
    }

    public enum EventSeverity { Info, Good, Minor, Major, Critical }

    public enum JobState { Assigned, InProgress, PickedUp, InTransit, SetDown, Completed, Failed }

    public enum SessionResult { None, PassedPrototypeRubric, NeedsPractice, NotPassed, Abandoned }
}
