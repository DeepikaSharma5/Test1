using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Threading.Tasks;

namespace UnitTest
{
    [TestClass]
    public class ApiTesting
    {
        [TestMethod]
        public async Task TestGetTokenAsync()
        {
            //var resultTuple = await ApiHelper.GetTokenAsync();
            //SessionData.Token = resultTuple.Item1;
            //var user = await ApiHelper.GetUserUat("ao1");
            //Assert.AreEqual(true, resultTuple.Item2);
            //Assert.AreEqual("ao1", user.Item2.Name);
        }

        //[TestMethod]
        //public async Task TestTokenTimer()
        //{
        //    var firstResultTuple = await ApiHelper.GetTokenAsync();
        //    SessionData.Token = firstResultTuple.Item1;
        //    var firstToken = firstResultTuple.Item1.access_token;
        //    SessionData.TokenTimerStart();

        //    Thread firstTimerThread = new Thread(TimerThread);
        //    firstTimerThread.Start();
        //    firstTimerThread.Join();
        //    var secondToken = SessionData.Token.access_token;

        //    Thread secondTimerThread = new Thread(TimerThread);
        //    secondTimerThread.Start();
        //    secondTimerThread.Join();
        //    var thirdToken = SessionData.Token.access_token;

        //    Assert.AreNotEqual(firstToken, secondToken);
        //    Assert.AreNotEqual(firstToken, thirdToken);
        //    Assert.AreNotEqual(secondToken, thirdToken);
        //}

        //private async void TimerThread()
        //{
        //    await Task.Delay(6000);
        //}
    }
}