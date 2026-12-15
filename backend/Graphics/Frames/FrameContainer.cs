using System.Collections.Generic;
using SMWControlibBackend.Interaction;

namespace SMWControlibBackend.Graphics.Frames
{
    public class FrameContainer
    {
        public string Name;
        public string[] HitboxesNames;
        public string[] InteractionPointsNames;
        public TileMaskContainer[] TileMasks;
        public int MidX;
        public int MidY;
        public bool Dynamic;
        public int DynamicSizeId;
        // XmlSerializer writes a byte array as Base64.
        public byte[] DynamicGraphics;

        public void ToFrameContainer(Frame f, List<HitBox> hbs, List<InteractionPoint> ips)
        {
            Name = f.Name;
            MidX = f.MidX;
            MidY = f.MidY;
            Dynamic = f.Dynamic;
            if (Dynamic)
            {
                if (f.DynSize == null || f.GFX == null || f.GFX.Length != 64 * f.DynSize.Height)
                    throw new System.IO.InvalidDataException("Invalid graphics for dynamic pose " + f.Name);
                DynamicSizeId = f.DynSize;
                DynamicGraphics = f.GFX;
            }
            HitboxesNames = new string[f.HitBoxes.Count];
            int i = 0;
            foreach (HitBox hb in f.HitBoxes)
            {
                HitboxesNames[i] = "" + hbs.FindIndex(box => ReferenceEquals(box, hb)) + "_" + hb.Name;
                i++;
            }

            InteractionPointsNames = new string[f.InteractionPoints.Count];
            i = 0;
            foreach (InteractionPoint hb in f.InteractionPoints)
            {
                InteractionPointsNames[i] = "" + ips.IndexOf(hb) + "_" + hb.Name;
                i++;
            }

            TileMasks = new TileMaskContainer[f.TilesLenght];
            i = 0;

            foreach(TileMask tm in f.Tiles)
            {
                TileMasks[i] = new TileMaskContainer();
                TileMasks[i].ToTileMaskContainer(tm);
                i++;
            }
        }
    }
}
