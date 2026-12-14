namespace SMWControlibBackend.Interaction
{
    public class RectangleHitboxContainer : HitboxContainer
    {
        public int Width, Height;
        public int? MirroredXOffset, MirroredYOffset;
        public string OnPlayerCollision, OnPlayerNonCollision;

        public override HitBox ToHitBox()
        {
            RectangleHitBox hb = (RectangleHitBox)base.ToHitBox();
            hb.Width = Width;
            hb.Height = Height;
            hb.MirroredXOffset = MirroredXOffset;
            hb.MirroredYOffset = MirroredYOffset;
            hb.OnPlayerCollision = OnPlayerCollision;
            hb.OnPlayerNonCollision = OnPlayerNonCollision;
            return hb;
        }
        public override void ToHitboxContainer(HitBox hb)
        {
            RectangleHitBox rhb = ((RectangleHitBox)hb);
            base.ToHitboxContainer(rhb);
            Width = rhb.Width;
            Height = rhb.Height;
            MirroredXOffset = rhb.MirroredXOffset;
            MirroredYOffset = rhb.MirroredYOffset;
            OnPlayerCollision = rhb.OnPlayerCollision;
            OnPlayerNonCollision = rhb.OnPlayerNonCollision;
        }
    }
}
