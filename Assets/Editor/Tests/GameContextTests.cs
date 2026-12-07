using NUnit.Framework;
using TheGamerUrso.Core;
using UnityEngine;
using UnityEngine.TestTools;

namespace TheGamerUrso.Tests
{
    /// <summary>
    /// EditMode tests for the GameContext service locator.
    /// Each test uses its own private service type so the static cache never leaks between tests.
    /// </summary>
    public class GameContextTests
    {
        private interface ITestServiceA { }
        private interface ITestServiceB { }
        private class TestServiceA : ITestServiceA { }
        private class TestServiceB : ITestServiceB { }

        //====================================================================================================
        [Test]
        public void Get_ReturnsRegisteredService()
        {
            var service = new TestServiceA();
            GameContext.Register<ITestServiceA>(service);
            try
            {
                Assert.AreSame(service, GameContext.Get<ITestServiceA>());
            }
            finally
            {
                GameContext.Unregister<ITestServiceA>(service);
            }
        }
        //====================================================================================================
        [Test]
        public void Get_AfterUnregister_ReturnsNullAndWarns()
        {
            var service = new TestServiceB();
            GameContext.Register<ITestServiceB>(service);
            GameContext.Unregister<ITestServiceB>(service);

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("not registered"));
            Assert.IsNull(GameContext.Get<ITestServiceB>());
        }
        //====================================================================================================
        [Test]
        public void Register_Twice_KeepsFirstServiceAndWarns()
        {
            var first = new TestServiceA();
            var second = new TestServiceA();
            GameContext.Register<ITestServiceA>(first);
            try
            {
                LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("already registered"));
                GameContext.Register<ITestServiceA>(second);
                Assert.AreSame(first, GameContext.Get<ITestServiceA>());
            }
            finally
            {
                GameContext.Unregister<ITestServiceA>(first);
            }
        }
        //====================================================================================================
        [Test]
        public void Unregister_WithDifferentInstance_KeepsRegisteredService()
        {
            var registered = new TestServiceA();
            var other = new TestServiceA();
            GameContext.Register<ITestServiceA>(registered);
            try
            {
                GameContext.Unregister<ITestServiceA>(other);
                Assert.AreSame(registered, GameContext.Get<ITestServiceA>());
            }
            finally
            {
                GameContext.Unregister<ITestServiceA>(registered);
            }
        }
    }
}
