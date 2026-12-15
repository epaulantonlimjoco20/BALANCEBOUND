using BalanceBound.Physics;
using NUnit.Framework;
using System.Collections;
using UnityEngine.TestTools;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BalanceBound.Tests
{
    /// <summary>Real Box2D simulation in an isolated physics scene, not a torque approximation.</summary>
    public sealed class SeesawPhysicsTests
    {
        private Scene scratch, original;
        private PhysicsScene2D simulation;
        private SeesawController plank;
        private Rigidbody2D blue, green;
        private SeesawPhysicsConfig config;

        [SetUp]
        public void SetUp()
        {
            original = SceneManager.GetActiveScene();
            scratch = SceneManager.CreateScene("BalanceBound Physics Test", new CreateSceneParameters(LocalPhysicsMode.Physics2D));
            SceneManager.SetActiveScene(scratch);
            simulation = scratch.GetPhysicsScene2D();
            config = ScriptableObject.CreateInstance<SeesawPhysicsConfig>();
            var anchor = new GameObject("Static anchor", typeof(Rigidbody2D)).GetComponent<Rigidbody2D>();
            anchor.bodyType = RigidbodyType2D.Static;
            var go = new GameObject("Test plank", typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(HingeJoint2D), typeof(SeesawController));
            plank = go.GetComponent<SeesawController>();
            plank.Configure(config, anchor);
            blue = Weight("Blue", -3.2f);
            green = Weight("Green", 3.2f);
        }

        private static Rigidbody2D Weight(string name, float x)
        {
            var go = new GameObject(name, typeof(Rigidbody2D), typeof(CircleCollider2D));
            var body = go.GetComponent<Rigidbody2D>();
            body.position = new Vector2(x, 0.76f);
            body.mass = 1.2f;
            body.angularDamping = 1.7f;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            go.GetComponent<CircleCollider2D>().radius = 0.58f;
            return body;
        }

        private void Step(int count)
        { for (int i = 0; i < count; i++) Assert.That(simulation.Simulate(1f / 60f), Is.True); }

        [Test]
        public void A_EqualInitialWeightsStayNearHorizontalWithoutPivotDrift()
        {
            Step(180);
            Assert.That(Mathf.Abs(plank.Angle), Is.LessThan(3f));
            Assert.That(plank.Body.position.magnitude, Is.LessThan(0.025f));
        }

        [Test]
        public void B_WeightFartherLeftCreatesRealCounterclockwiseTorque()
        {
            blue.position = new Vector2(-4.2f, 0.76f);
            Step(70);
            Assert.That(plank.Angle, Is.GreaterThan(0.5f));
            Assert.That(plank.Body.position.magnitude, Is.LessThan(0.04f));
        }

        [Test]
        public void C_EqualSymmetricOutwardPositionsRemainBalanced()
        {
            blue.position = new Vector2(-4.1f, 0.76f);
            green.position = new Vector2(4.1f, 0.76f);
            Step(150);
            Assert.That(Mathf.Abs(plank.Angle), Is.LessThan(3f));
        }

        [Test]
        public void D_JumpingProducesBallisticMotionAndChangesPlankLoad()
        {
            Step(30);
            float y = blue.position.y;
            blue.AddForce(Vector2.up * 6.5f, ForceMode2D.Impulse);
            Step(1);
            Assert.That(blue.linearVelocity.y, Is.GreaterThan(4));
            Assert.That(blue.position.y, Is.GreaterThan(y));
            Step(12);
            Assert.That(blue.position.y, Is.GreaterThan(y + 0.5f));
            Assert.That(Mathf.Abs(plank.Body.angularVelocity), Is.GreaterThan(0.2f));
        }

        [Test]
        public void E_LandingContactsThePlankAndTransfersAngularImpulse()
        {
            blue.position = new Vector2(-3.2f, 2.5f);
            blue.linearVelocity = Vector2.down * 2;
            bool contacted = false;
            float angularSpeed = 0;
            for (int i = 0; i < 90; i++)
            {
                Vector2 before = blue.position;
                Step(1);
                contacted |= blue.IsTouching(plank.GetComponent<BoxCollider2D>());
                angularSpeed = Mathf.Max(angularSpeed, Mathf.Abs(plank.Body.angularVelocity));
                Assert.That(Vector2.Distance(before, blue.position), Is.LessThan(0.8f), "Unexpected position discontinuity.");
            }
            Assert.That(contacted, Is.True);
            Assert.That(angularSpeed, Is.GreaterThan(1));
        }

        [Test]
        public void F_LargeAngularImpulseCannotDetachOrPassJointLimits()
        {
            Object.DestroyImmediate(blue.gameObject);
            Object.DestroyImmediate(green.gameObject);
            plank.Body.AddTorque(650, ForceMode2D.Impulse);
            for (int i = 0; i < 240; i++)
            {
                Step(1);
                Assert.That(Mathf.Abs(plank.Angle), Is.LessThan(36.5f));
                Assert.That(plank.Body.position.magnitude, Is.LessThan(0.04f));
                Assert.That(plank.JointIntact, Is.True);
            }
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (original.IsValid()) SceneManager.SetActiveScene(original);
            if (scratch.IsValid()) yield return SceneManager.UnloadSceneAsync(scratch);
            if (config != null) Object.DestroyImmediate(config);
        }
    }
}
