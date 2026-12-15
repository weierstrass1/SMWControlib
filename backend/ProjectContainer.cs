using System.Collections.Generic;
using SMWControlibBackend.Interaction;
using SMWControlibBackend.Graphics.Frames;
using System.Xml.Serialization;
using System.IO;
using SMWControlibBackend.Graphics;
using System.Text.RegularExpressions;

namespace SMWControlibBackend
{
    public sealed class HitmanSpriteProperty
    {
        public string PropertyName { get; set; }
        public string Value { get; set; }
    }

    [XmlRoot("DyxProject")]
    public class ProjectContainer
    {
        public byte[] SP12;
        public byte[] SP34;
        [XmlArray("HitboxContainers")]
        [XmlArrayItem("HitboxContainer", typeof(HitboxContainer))]
        [XmlArrayItem("RectangleHitboxContainer", typeof(RectangleHitboxContainer))]
        [XmlArrayItem("InteractionPointContainer", typeof(InteractionPointContainer))]
        public HitboxContainer[] Hitboxes;
        public InteractionPointContainer[] InteractionPoints;
        public FrameContainer[] Frames;
        public AnimationContainer[] Animations;
        [XmlAttribute]
        public int Version;
        public bool Dynamic;
        public bool DonkeyKongCountry;
        public int? PivotX, PivotY;
        public int ObjectClipping, SpriteClipping;
        public string PixiJson;
        public HitmanSpriteProperty[] HitmanProperties;
        public bool UseHitmanCallbacks;
        public string[] ActionNames;
        public GlobalColorPaletteContainer GlobalPalette;

        public void GetAttributes(Frame[] frames, Animation[] animations, bool dynamic, byte[] sp12, byte[] sp34)
        {
            GlobalPalette = new GlobalColorPaletteContainer();
            GlobalPalette.ToGlobalColorPaletteContainer();
            Version = 1;
            Dynamic = dynamic;
            SP12 = sp12;
            SP34 = sp34;
            List<HitBox> hbs = new List<HitBox>();
            List<InteractionPoint> ips = new List<InteractionPoint>();
            foreach(Frame f in frames)
            {
                foreach (HitBox hb in f.HitBoxes)
                {
                    if (!hbs.Exists(box => ReferenceEquals(box, hb)))
                    {
                        hbs.Add(hb);
                    }
                }

                foreach (InteractionPoint hb in f.InteractionPoints)
                {
                    if (!ips.Contains(hb))
                    {
                        ips.Add(hb);
                    }
                }
            }

            Hitboxes = new HitboxContainer[hbs.Count];
            int i = 0;

            foreach (HitBox hb in hbs)
            {
                if(hb.GetType() == typeof(RectangleHitBox))
                {
                    Hitboxes[i] = new RectangleHitboxContainer();
                }
                else
                {
                    Hitboxes[i] = new HitboxContainer();
                }
                Hitboxes[i].ToHitboxContainer(hb);
                Hitboxes[i].Name = "" + i + "_" + Hitboxes[i].Name;
                i++;
            }

            InteractionPoints = new InteractionPointContainer[ips.Count];
            i = 0;

            foreach (InteractionPoint hb in ips)
            {
                InteractionPoints[i] = new InteractionPointContainer();
                InteractionPoints[i].ToHitboxContainer(hb);
                InteractionPoints[i].Name = "" + i + "_" + InteractionPoints[i].Name;
                i++;
            }

            Frames = new FrameContainer[frames.Length];
            i = 0;

            foreach(Frame f in frames)
            {
                Frames[i] = new FrameContainer();
                Frames[i].ToFrameContainer(f, hbs, ips);
                i++;
            }

            Animations = new AnimationContainer[animations.Length];

            for (i = 0; i < animations.Length; i++)
            {
                Animations[i] = new AnimationContainer();
                Animations[i].ToAnimationContainer(animations[i]);
            }
        }

        public void Serialize(string path)
        {
            string temporary = Path.GetFullPath(path) + "." + System.Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var stream = File.Create(temporary))
                    new XmlSerializer(typeof(ProjectContainer)).Serialize(stream, this);
                File.Move(temporary, path, overwrite: true);
            }
            finally
            {
                File.Delete(temporary);
            }
        }

        public static ProjectContainer Deserialize(string path)
        {
            using var stream = File.OpenRead(path);
            var project = (ProjectContainer)new XmlSerializer(typeof(ProjectContainer)).Deserialize(stream);
            if (project.Version != 1)
                throw new InvalidDataException(Language.Ui("Unsupported DYx project version."));
            return project;
        }

        public Animation[] GetAnimations(Frame[] frames)
        {
            if (Animations == null || Animations.Length <= 0)
                return new Animation[0];
            Animation[] animations = new Animation[Animations.Length];

            for (int i = 0; i < animations.Length; i++)
            {
                animations[i] = Animations[i].ToAnimation(frames);
            }

            return animations;
        }
        string startNumbsPattern = @"^\d+_";
        public Frame[] GetFrames(Tile[,] t16SP12, Tile[,] t16SP34, Tile[,] t8SP12, Tile[,] t8SP34)
        {
            int l = 0;
            if (Hitboxes != null) l = Hitboxes.Length;
            HitBox[] hbs = new HitBox[l];

            for (int i = 0; i < l; i++)
            {
                hbs[i] = Hitboxes[i].ToHitBox();
            }

            l = 0;
            if (InteractionPoints != null) l = InteractionPoints.Length;
            InteractionPoint[] ips = new InteractionPoint[l];

            for (int i = 0; i < l; i++)
            {
                ips[i] = (InteractionPoint)InteractionPoints[i].ToHitBox();
            }

            Frame[] frs = new Frame[Frames?.Length ?? 0];

            for (int i = 0; i < frs.Length; i++)
            {
                frs[i] = new Frame()
                {
                    MidX = Frames[i].MidX,
                    MidY = Frames[i].MidY,
                    Name = Frames[i].Name,
                    Dynamic = Frames[i].Dynamic,
                    GFX = Frames[i].DynamicGraphics,
                    DynSize = Frames[i].Dynamic ? (DynamicSize)Frames[i].DynamicSizeId : null
                };
                Tile[,] pose16 = t16SP34;
                Tile[,] pose8 = t8SP34;
                byte[,] colors = null;
                if (frs[i].Dynamic)
                {
                    Frame frame = frs[i];
                    if (frame.DynSize == null || frame.GFX == null || frame.GFX.Length != 64 * frame.DynSize.Height)
                        throw new InvalidDataException(Language.Ui("Invalid graphics for dynamic pose {0}", frame.Name));

                    // Each dynamic pose needs its own tile instances so animation previews do not share colors.
                    colors = SnesGraphics.GenerateGFX(frame.GFX);
                    pose16 = new Tile[15, 15];
                    pose8 = new Tile[16, 16];
                }
                foreach (TileMaskContainer tile in Frames[i].TileMasks)
                {
                    if (colors != null && tile.SP != 0 && !tile.UsesGlobalGraphics)
                    {
                        tile.GetTileCoordinates(out int column, out int row);
                        Tile[,] poseTiles = tile.Size == 16 ? pose16 : pose8;
                        poseTiles[column, row] ??= Tile.CreateFromGraphics(colors, column, row, tile.Size);
                    }
                    frs[i].AddTile(tile.UsesGlobalGraphics
                        ? tile.ToTileMask(t16SP12, t16SP34, t8SP12, t8SP34)
                        : tile.ToTileMask(t16SP12, pose16, t8SP12, pose8));
                }
                for (int j = 0; j < Frames[i].HitboxesNames.Length; j++)
                {
                    for (int q = 0; q < hbs.Length; q++)
                    {
                        if(hbs[q].Name == Frames[i].HitboxesNames[j])
                        {
                            frs[i].HitBoxes.Add(hbs[q]);
                        }
                    }
                }
                for (int j = 0; j < Frames[i].InteractionPointsNames.Length; j++)
                {
                    for (int q = 0; q < ips.Length; q++)
                    {
                        if (ips[q].Name == Frames[i].InteractionPointsNames[j])
                        {
                            frs[i].InteractionPoints.Add(ips[q]);
                        }
                    }
                }
            }

            Match m;

            foreach(HitBox hb in hbs)
            {
                m = Regex.Match(hb.Name, startNumbsPattern);
                hb.Name = hb.Name.Substring(m.Length);
            }

            foreach (HitBox hb in ips)
            {
                m = Regex.Match(hb.Name, startNumbsPattern);
                hb.Name = hb.Name.Substring(m.Length);
            }

            return frs;
        }
    }
}
