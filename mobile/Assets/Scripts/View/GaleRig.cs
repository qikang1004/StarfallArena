using UnityEngine;

namespace Starfall.Mobile.View
{
    // The bow is painted into Gale's sprite. Keep the wind and arrow in its moving grip.
    internal sealed class GaleRig
    {
        readonly SpritePose pose;
        // Grip offsets from each painting's shoe pivot, in the unmirrored camera plane.
        // TransformPoint also applies the current stride, lean, roll and horizontal mirror.
        internal Vector3 BowGrip => pose.Body.TransformPoint(ArenaArt.GaleScale * (pose.View switch
        {
            SpriteView.Side => new Vector3(.54f,.66f,0),
            SpriteView.Back => new Vector3(.50f,.60f,0),
            _ => new Vector3(.68f,.72f,0)
        }));
        internal Vector3 ArrowTip { get; private set; }

        internal GaleRig(SpritePose pose) => this.pose = pose;

        internal void Pose(Vector3 direction, float draw)
        {
            var axis = direction.sqrMagnitude > .001f ? SpritePose.Project(direction).normalized :
                Vector3.right*Mathf.Sign(pose.Body.localScale.x);
            ArrowTip = BowGrip + ArenaArt.CameraPlane*axis*Mathf.Lerp(.66f,.39f,draw);
        }
    }
}
