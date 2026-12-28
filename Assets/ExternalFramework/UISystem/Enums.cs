namespace UISystem
{
    public enum PopupName
    {
        None = 0,
        LoadingPopup,
        WarningPopup,
        VectorPause = 100,
        VectorCompletion = 101,
        NoNetworkPopup,
    }
    public enum ScreenName
    {
        None = 0,
        CranePOIDataScreen,
        ShipPOIDataScreen,
        VehiclePOIDataScreen,
        RTSPPlayerScreen,
        PlacementCategoryScreen,
        PlacementObjectSelectionScreen,
        PlacementPropertiesScreen,
        RoadSelectionScreen,
        HomeScreen,
        BuilderScreen,
        SplashScreen,
        WebViewScreen,
        VesselTableScreen,
        BerthSelectionScreen,
        BerthPOIDataScreen,
        HeavyTrafficScreen,
        ModerateTrafficScreen,
        LowTrafficScreen,
        VTSVesselDataScreen,
        CameraAlertScreen,
        RealtimeBerthDataScreen,
        LoginScreen,
        PlotInfoScreen,
        InitScreen,
        ContainerInventoryScreen,
        CraneInventoryScreen,
        VectorGameplay = 100,
    }
}
public enum InputType
{
    Joystick,
    MotionStick
}
