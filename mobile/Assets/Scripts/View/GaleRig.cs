using Starfall.Mobile.Core;
using UnityEngine;

namespace Starfall.Mobile.View
{
    // The bow's +Z axis is the shot direction. Both string segments, the arrow and
    // the drawing hand share one moving nock point in its local coordinate system.
    internal sealed class GaleRig
    {
        internal const float ArrowLength = 1.28f;
        internal static Vector3 Nock(int side) => new Vector3(0,.975f*side,-.184f);
        readonly Transform bow, upper, lower, arrow, grip, hand, mantle;
        Vector3 previous;
        internal Vector3 ArrowTip => arrow.TransformPoint(Vector3.forward*ArrowLength);
        internal Vector3 BowGrip => bow.position;

        internal float Gait(Vector3 position, float dt, float speed)
        {
            float distance = (position-previous).magnitude;
            previous = position;
            return .2f+.8f*Mathf.Clamp01(distance/Mathf.Max(.0001f,dt*speed));
        }

        internal GaleRig(Transform bow, Transform upper, Transform lower, Transform arrow, Transform grip, Transform hand,
            Transform mantle)
        {
            this.bow = bow;
            this.upper = upper;
            this.lower = lower;
            this.arrow = arrow;
            this.grip = grip;
            this.hand = hand;
            this.mantle = mantle;
            arrow.gameObject.SetActive(false);
        }

        static void Stretch(Transform bone, Vector3 end, float length)
        {
            var delta = end - bone.localPosition;
            bone.localRotation = Quaternion.FromToRotation(Vector3.forward,delta);
            bone.localScale = new Vector3(1,1,delta.magnitude/length);
        }

        internal void Pose(MobileHero hero, Transform leftArm, Transform rightArm, Vector3 direction,
            float rest, float swing, float brace, float lift, float release, float ready, float progress, bool rolling)
        {
            bool charge = hero.IsAlive && hero.Charging;
            float windup = charge ? Mathf.SmoothStep(.24f,1,hero.Charge) : 0;
            float attack = charge ? 1 : Mathf.Max(release,ready*.46f);
            float pull = charge ? windup : release*Mathf.Clamp01(1-progress*7);
            bool nocked = charge || pull>.03f;
            if (arrow.gameObject.activeSelf!=nocked) arrow.gameObject.SetActive(nocked);
            // The split mantle fans out on full draw and folds in during a roll.
            mantle.localRotation = Quaternion.Euler(rolling ? 29 : -12*pull-18*lift+5*rest,12*swing,4*rest-7*swing);
            float spread=rolling ? .69f : 1+.11f*pull+.14f*lift;
            mantle.localScale=new Vector3(spread,1,1);
            // Stow the bow outside the hair silhouette, then raise it into the aim plane.
            var restAxis = new Vector3(-1,.15f+.12f*rest,-.48f);
            var restGrip = new Vector3(-.922f,.769f+.038f*rest+.49f*lift,-.413f+.142f*swing);
            if (rolling) restGrip = new Vector3(-.5f,.688f,-.461f);
            var localAim = bow.parent.InverseTransformDirection(direction);
            var shoulder = new Vector3(-.093f,.818f+.105f*pull,-.35f);
            bow.localPosition = Vector3.Lerp(restGrip,shoulder+localAim*(.638f+.217f*pull),attack);
            var resting = Quaternion.LookRotation(restAxis,new Vector3(.4f,.56f,.81f));
            var target = Quaternion.LookRotation(localAim,Vector3.up+Vector3.forward*(.48f+.35f*pull));
            bow.localRotation = Quaternion.Slerp(resting,target,attack);
            arrow.localPosition = new Vector3(0,0,Nock(1).z-.664f*pull);
            upper.localPosition = Nock(1);
            lower.localPosition = Nock(-1);
            Stretch(upper,arrow.localPosition,1);
            Stretch(lower,arrow.localPosition,1);
            grip.localPosition = bow.localPosition;
            var free = new Vector3(.571f,.491f+.043f*rest+.49f*brace+.68f*lift,-.557f-.212f*swing);
            var draw = bow.localPosition+bow.localRotation*arrow.localPosition;
            // The fingers release at the start of the shot, then spring back past the cheek.
            var followThrough = new Vector3(.415f,.895f,-.47f)-localAim*.19f;
            hand.localPosition = Vector3.Lerp(free,charge ? draw :
                Vector3.Lerp(draw,followThrough,Mathf.Clamp01(progress*7)),attack);
            Stretch(leftArm,grip.localPosition,.605f);
            Stretch(rightArm,hand.localPosition,.605f);
        }
    }
}
