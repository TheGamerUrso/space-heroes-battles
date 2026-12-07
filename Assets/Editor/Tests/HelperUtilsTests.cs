using NUnit.Framework;
using UnityEngine;

namespace TheGamerUrso.Tests
{
    /// <summary>
    /// EditMode tests for the pure math helpers in HelperUtils.
    /// </summary>
    public class HelperUtilsTests
    {
        private const float Tolerance = 0.001f;

        //====================================================================================================
        [TestCase(1f, 0f, 0f)]
        [TestCase(0f, 1f, 90f)]
        [TestCase(-1f, 0f, 180f)]
        [TestCase(0f, -1f, 270f)]
        public void GetAngleFromVectorFloat_ReturnsAngleIn0To360(float x, float y, float expected)
        {
            Assert.AreEqual(expected, HelperUtils.GetAngleFromVectorFloat(new Vector3(x, y, 0f)), Tolerance);
        }
        //====================================================================================================
        [TestCase(0f)]
        [TestCase(45f)]
        [TestCase(200f)]
        [TestCase(315f)]
        public void GetVectorFromAngle_RoundTripsThroughGetAngleFromVectorFloat(float angle)
        {
            Vector3 dir = HelperUtils.GetVectorFromAngle(angle);
            Assert.AreEqual(1f, dir.magnitude, Tolerance);
            Assert.AreEqual(angle, HelperUtils.GetAngleFromVectorFloat(dir), Tolerance);
        }
        //====================================================================================================
        [Test]
        public void GetAngleFromVectorIn3D_ForwardIsZeroAndRightIs90()
        {
            Assert.AreEqual(0f, HelperUtils.GetAngleFromVectorIn3D(Vector3.forward), Tolerance);
            Assert.AreEqual(90f, HelperUtils.GetAngleFromVectorIn3D(Vector3.right), Tolerance);
        }
    }
}
