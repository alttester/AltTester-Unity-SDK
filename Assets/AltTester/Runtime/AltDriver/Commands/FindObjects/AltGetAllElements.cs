/*
    Copyright(C) 2026 Altom Consulting
*/

namespace AltTester.AltTesterSDK.Driver.Commands
{
    public class AltGetAllElements : AltBaseFindObjects
    {
        AltFindObjectsParams cmdParams;

        public AltGetAllElements(IDriverCommunication commHandler, By cameraBy, string cameraValue, bool enabled, bool withText = false) : base(commHandler)
        {
            cmdParams = new AltFindObjectsParams("//*", cameraBy, SetPath(cameraBy, cameraValue), enabled);
            cmdParams.withText = withText;
        }
        public System.Collections.Generic.List<AltObject> Execute()
        {
            CommHandler.Send(cmdParams);
            return ReceiveListOfAltObjects(cmdParams);
        }
    }
}
