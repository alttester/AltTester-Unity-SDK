/*
    Copyright(C) 2026 Altom Consulting
*/

using System.Collections.Generic;

namespace AltTester.AltTesterSDK.Driver.Commands
{
    public class AltGetAllLoadedScenesAndObjects : AltBaseFindObjects
    {

        private AltGetAllLoadedScenesAndObjectsParams cmdParams;
        public AltGetAllLoadedScenesAndObjects(IDriverCommunication commHandler, bool enabled, bool withText = false) : base(commHandler)
        {
            cmdParams = new AltGetAllLoadedScenesAndObjectsParams("//*", By.NAME, "//*", enabled);
            cmdParams.withText = withText;
        }
        public List<AltObjectLight> Execute()
        {
            CommHandler.Send(cmdParams);
            return CommHandler.Recvall<List<AltObjectLight>>(cmdParams);

        }
    }
}
