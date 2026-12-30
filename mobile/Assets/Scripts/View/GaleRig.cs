using UnityEngine;

namespace Starfall.Mobile.View
{
    // The bow is painted into Gale's sprite. Keep the wind and arrow in its moving grip.
    internal sealed class GaleRig
    {
        readonly Transform body;
        internal Vector3 BowGrip => body.TransformPoint(new Vector3(.68f,.72f,0)*ArenaArt.GaleScale);
        internal Vector3 ArrowTip { get; private set; }

        internal GaleRig(Transform body) => this.body = body;

        internal void Pose(Vector3 direction, float draw)
        {
            var axis = direction.sqrMagnitude > .001f ? SpritePose.Project(direction).normalized :
                Vector3.right*Mathf.Sign(body.localScale.x);
            ArrowTip = BowGrip + ArenaArt.CameraPlane*axis*Mathf.Lerp(.66f,.39f,draw);
        }
    }
}
