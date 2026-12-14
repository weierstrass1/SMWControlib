namespace SMWControlibBackend.Graphics
{
    public class TileMaskContainer
    {
        public int XDisp;
        public int YDisp;
        public int SP;
        public int PalId;
        public int Size;
        public int Priority;
        public bool FlipX;
        public bool FlipY;
        public string Tile;
        public bool UsesGlobalGraphics;
        public int? MirroredXOffset, MirroredYOffset;

        public TileMask ToTileMask(Tile[,] t16SP12, Tile[,] t16SP34, Tile[,] t8SP12, Tile[,] t8SP34)
        {
            Tile[,] t;

            if(SP == 0)
            {
                if (Size == 16) t = t16SP12;
                else t = t8SP12;
            }
            else
            {
                if (Size == 16) t = t16SP34;
                else t = t8SP34;
            }

            GetTileCoordinates(out int column, out int row);

            TileSP sp = TileSP.SP01;
            if (SP > 0) sp = TileSP.SP23;

            TileMask tm = new TileMask(sp, t[column, row], 2, FlipX, FlipY);

            tm.XDisp = XDisp;
            tm.YDisp = YDisp;
            tm.Palette = (PaletteId)PalId;
            tm.Priority = (TilePriority)Priority;
            tm.UsesGlobalGraphics = UsesGlobalGraphics;
            tm.MirroredXOffset = MirroredXOffset;
            tm.MirroredYOffset = MirroredYOffset;
            return tm;
        }

        internal void GetTileCoordinates(out int column, out int row)
        {
            column = System.Convert.ToInt32(Tile.Substring(2, 1), 16);
            row = System.Convert.ToInt32(Tile.Substring(1, 1), 16);
        }

        public void ToTileMaskContainer(TileMask tm)
        {
            XDisp = tm.XDisp;
            YDisp = tm.YDisp;
            SP = (int)tm.SP;
            PalId = (int)tm.Palette;
            Size = tm.Size;
            Priority = (int)tm.Priority;
            FlipX = tm.FlipX;
            FlipY = tm.FlipY;
            Tile = tm.Tile;
            UsesGlobalGraphics = tm.UsesGlobalGraphics;
            MirroredXOffset = tm.MirroredXOffset;
            MirroredYOffset = tm.MirroredYOffset;
        }
    }
}
