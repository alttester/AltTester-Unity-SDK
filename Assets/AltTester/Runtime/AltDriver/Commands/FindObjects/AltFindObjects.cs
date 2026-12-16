/*
    Copyright(C) 2026 Altom Consulting
*/

namespace AltTester.AltTesterSDK.Driver.Commands
{
    public class AltFindObjects : AltBaseFindObjects
    {
        AltFindObjectsParams cmdParams;

        public AltFindObjects(IDriverCommunication commHandler, By by, string value, By cameraBy, string cameraValue, bool enabled, bool withText = false) : base(commHandler)
        {
            cmdParams = new AltFindObjectsParams(SetPath(by, value), cameraBy, SetPath(cameraBy, cameraValue), enabled);
            cmdParams.withText = withText;
        }
        public System.Collections.Generic.List<AltObject> Execute()
        {
            CommHandler.Send(cmdParams);
            return ReceiveListOfAltObjects(cmdParams);
        }
    }
}
