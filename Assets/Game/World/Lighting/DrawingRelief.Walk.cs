using UnityEngine;

namespace Landing.World
{
    public partial class DrawingRelief
    {
        private void BindWalk(Sprite pose, Sprite step, bool isArmed)
        {
            Rect area = step.rect;
            Texture2D texture = step.texture;
            float mirror = 1;
            if (_isPoseMirrored)
            {
                mirror = -1;
            }

            var rect = new Vector4(area.x / texture.width, area.y / texture.height,
                area.width / texture.width, area.height / texture.height);
            Vector4 belt = _art.Hems.GetBelt(pose.name);
            MilaLegArt leg = _art.Hems.GetLeg(Views.Column);
            Vector4 foot = leg.Bounds;
            foot.w = mirror;
            Vector4 cut = Vector4.zero;
            if (isArmed)
            {
                cut = GetWaist(pose.name);
            }

            Sprite lining = leg.Lining;
            Rect region = lining.rect;
            Texture2D sheet = lining.texture;
            var patch = new Vector4(region.x / sheet.width, region.y / sheet.height,
                region.width / sheet.width, region.height / sheet.height);
            _properties.SetTexture("_FoldedKnees", pose.texture);
            _properties.SetTexture("_Underlay", sheet);
            _properties.SetVector("_Patch", patch);
            _properties.SetVector("_LegPaint", leg.Centres);
            _properties.SetVector("_ClothBand", leg.Band);
            _properties.SetVector("_StepCut", cut);
            _properties.SetVector("_StepRect", rect);
            float crown = _art.Hems.GetCrown(pose.name);
            float unit = region.height / MilaHems.GuideHeight;
            var basis = new Vector4(area.height / area.width, crown, unit / sheet.width, unit / sheet.height);
            _properties.SetVector("_StepBasis", basis);
            _properties.SetVector("_FootSpan", foot);
            _properties.SetVector("_MilaBelt", belt);
            _properties.SetTexture("_MilaHems", _art.Hems.Contours);
            _mark.SetVector("_FootSpan", Vector4.zero);
        }
    }
}
