using NUnit.Framework;
using TheGamerUrso.Core;
using UnityEngine;

namespace TheGamerUrso.Tests
{
    /// <summary>
    /// EditMode tests for the type-keyed EventBus behind EventManager.
    /// </summary>
    public class EventBusTests
    {
        private class PingEvent { public int Value; }
        private class OtherEvent { }

        private EventBus bus;

        //====================================================================================================
        [SetUp]
        public void SetUp() => bus = ScriptableObject.CreateInstance<EventBus>();
        //====================================================================================================
        [TearDown]
        public void TearDown() => Object.DestroyImmediate(bus);
        //====================================================================================================
        [Test]
        public void Publish_CallsEverySubscriberWithTheEvent()
        {
            int first = 0, second = 0;
            bus.Subscribe<PingEvent>(e => first = e.Value);
            bus.Subscribe<PingEvent>(e => second = e.Value);

            bus.Publish(new PingEvent { Value = 7 });

            Assert.AreEqual(7, first);
            Assert.AreEqual(7, second);
        }
        //====================================================================================================
        [Test]
        public void Publish_OnlyReachesSubscribersOfThatType()
        {
            bool otherCalled = false;
            bus.Subscribe<OtherEvent>(_ => otherCalled = true);

            bus.Publish(new PingEvent());

            Assert.IsFalse(otherCalled);
        }
        //====================================================================================================
        [Test]
        public void Unsubscribe_StopsDelivery()
        {
            int calls = 0;
            System.Action<PingEvent> handler = _ => calls++;
            bus.Subscribe(handler);
            bus.Unsubscribe(handler);

            bus.Publish(new PingEvent());

            Assert.AreEqual(0, calls);
        }
        //====================================================================================================
        [Test]
        public void Publish_WithNoSubscribers_DoesNotThrow()
        {
            Assert.DoesNotThrow(() => bus.Publish(new PingEvent()));
        }
        //====================================================================================================
        [Test]
        public void ClearAll_RemovesEverySubscriber()
        {
            int calls = 0;
            bus.Subscribe<PingEvent>(_ => calls++);
            bus.ClearAll();

            bus.Publish(new PingEvent());

            Assert.AreEqual(0, calls);
        }
    }
}
