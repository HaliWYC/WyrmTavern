namespace WyrmTavern.FerryLanding
{
    // This order is serialized by the study scene builder for both the walk and run sheets.
    public enum FerryIsometricSheet
    {
        BodyBase, BodyArthur, BodyHunter, BodyGuard,
        FaceArthur, FaceHunter, FaceGuard,
        BeardHunter, BeardGuard,
        HairArthur, HairHunter, HairGuard,
        OverlayHunter
    }

    // A fitting belongs to one visitor for this session. Switching control or
    // resetting positions never changes a visitor's face or the selected pieces.
    public sealed class FerryIsometricLook
    {
        private static readonly FerryIsometricSheet[] Bodies =
        {
            FerryIsometricSheet.BodyBase, FerryIsometricSheet.BodyArthur,
            FerryIsometricSheet.BodyHunter, FerryIsometricSheet.BodyGuard
        };

        private static readonly FerryIsometricSheet?[] Hairstyles =
        {
            null, FerryIsometricSheet.HairArthur, FerryIsometricSheet.HairHunter, FerryIsometricSheet.HairGuard
        };

        private static readonly FerryIsometricSheet?[] Beards =
        {
            null, FerryIsometricSheet.BeardHunter, FerryIsometricSheet.BeardGuard
        };

        private readonly int actor;
        private int coat, hair, beard;
        public FerryIsometricSheet Face { get; }
        public FerryIsometricSheet Body => Bodies[coat];
        public FerryIsometricSheet? Hair => Hairstyles[hair];
        public FerryIsometricSheet? Beard => Beards[beard];
        public FerryIsometricSheet? Overlay =>
            Body == FerryIsometricSheet.BodyHunter ? FerryIsometricSheet.OverlayHunter : null;

        public FerryIsometricLook(int actor)
        {
            this.actor = actor;
            Face = actor switch
            {
                0 => FerryIsometricSheet.FaceArthur,
                1 => FerryIsometricSheet.FaceHunter,
                2 => FerryIsometricSheet.FaceGuard,
                _ => throw new System.ArgumentOutOfRangeException(nameof(actor))
            };
            Restore();
        }

        public void Restore()
        {
            coat = hair = actor + 1;
            beard = actor;
        }

        public void NextOutfit() => coat = (coat + 1) % Bodies.Length;
        public void NextHair() => hair = (hair + 1) % Hairstyles.Length;
        public void NextBeard() => beard = (beard + 1) % Beards.Length;
        public void SetOutfit(bool visible) => coat = visible ? (coat == 0 ? actor + 1 : coat) : 0;
        public void SetHair(bool visible) => hair = visible ? (hair == 0 ? actor + 1 : hair) : 0;
    }
}
