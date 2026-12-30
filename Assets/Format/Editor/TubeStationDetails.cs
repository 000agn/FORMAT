using UnityEngine;
using static SafeHousePreview;
using static TubeStationPreview;

internal static class TubeStationDetails
{
    public static void Poster(Transform platform, float x, float y, float z, int side, int index,
        Material accent, Material frame, Material paper)
    {
        var poster = new GameObject("Framed fictional advert").transform;
        poster.SetParent(platform, false);
        poster.SetLocalPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(0, side < 0 ? 180 : 0, 0));
        int variant = Mathf.Abs(index) % 3;
        Block(poster, "Poster frame", 0, 0, 0, 1.92f, 1.53f, 0.14f, frame);
        Block(poster, "Poster print", 0, 0, -0.083f, 1.77f, 1.34f, 0.026f, paper);
        Block(poster, "Poster colour field", 0, 0.00f, -0.102f, 1.77f, 0.47f, 0.025f, accent);
        for (int line = 0; line < 3; line++)
        {
            float offset = line * 0.27f;
            Block(poster, "Printed illustration", -0.55f + offset, -0.28f + line * 0.11f, -0.12f,
                0.39f + variant * 0.07f, 0.14f, 0.015f, line == 1 ? paper : frame)
                .localRotation = Quaternion.Euler(0, 0, variant == 0 ? -13 : 15);
        }
        string headline = variant == 0 ? "MORROW TEA" : variant == 1 ? "NIGHT BUS FILMS" : "BOROUGH RADIO";
        Sign(poster, headline, 0, 0.36f, -0.13f, accent);
    }

    public static void WallSign(Transform parent, string caption, float x, float y, float wallZ,
        Material board, Material fixture)
    {
        Transform sign = Sign(parent, caption, x, y, wallZ - 0.22f, board);
        foreach (float side in new[] { -1f, 1f })
            Block(sign, "Wall sign bracket", side * caption.Length * 0.032f, 0, 0.11f, 0.064f, 0.15f, 0.31f, fixture);
    }

    public static void HangingSign(Transform parent, string caption, float x, float y, float z,
        float roofY, Material board, Material fixture)
    {
        Transform sign = Sign(parent, caption, x, y, z, board);
        float length = roofY - y - 0.12f;
        foreach (float side in new[] { -1f, 1f })
            Block(sign, "Ceiling sign hanger", side * caption.Length * 0.032f, 0.12f + length / 2f, 0.054f,
                0.045f, length, 0.047f, fixture);
    }

    public static void TrackBend(Transform platform, int side, float end, float platformHalfWidth, float roofHeight,
        Material floor, Material steel, Material dark, Material tiles)
    {
        var curve = new GameObject(side < 0 ? "West rail tunnel bend" : "East rail tunnel bend").transform;
        curve.SetParent(platform, false);
        const float openingHalf = 2.47f;
        float wallWidth = platformHalfWidth - openingHalf;
        foreach (float edge in new[] { -1f, 1f })
            Block(curve, "Tunnel end wall beside opening", side * end, roofHeight / 2, edge * (openingHalf + wallWidth / 2),
                0.32f, roofHeight, wallWidth, tiles, true);
        Block(curve, "Tunnel portal crown", side * end, (roofHeight + 4.16f) / 2, 0, 0.37f,
            roofHeight - 4.16f, openingHalf * 2, tiles, true);

        const int sectors = 10;
        const float radius = 14f;
        Vector3 previous = new Vector3(side * (end - 0.13f), 0, 0);
        for (int i = 1; i <= sectors; i++)
        {
            float theta = i / (float)sectors * 83f * Mathf.Deg2Rad;
            Vector3 next = new Vector3(side * (end + radius * Mathf.Sin(theta)), 0,
                side * radius * (1 - Mathf.Cos(theta)));
            Vector3 direction = (next - previous).normalized;
            var section = new GameObject("Bending track section").transform;
            section.SetParent(curve, false);
            section.SetLocalPositionAndRotation((previous + next) / 2f, Quaternion.LookRotation(direction));
            float length = Vector3.Distance(previous, next) + 0.38f;
            Block(section, "Ballast", 0, -0.13f, 0, 4.74f, 0.46f, length, dark, true);
            foreach (float rail in new[] { -0.718f, 0.718f, 0f, 1.24f })
                Block(section, "Curved steel rail", rail, 0.288f, 0, 0.07f, 0.04f, length, steel);
            Block(section, "Concrete sleeper", 0.09f, 0.161f, -0.31f, 2.76f, 0.105f, 0.23f, floor);
            Block(section, "Concrete sleeper", 0.09f, 0.161f, 0.47f, 2.76f, 0.105f, 0.23f, floor);
            foreach (float edge in new[] { -1f, 1f })
                Block(section, "Tunnel wall", edge * openingHalf, 1.08f, 0, 0.29f, 2.16f, length + 0.08f, dark, true);
            Transform arch = Vault(section, "Curved tube roof", length + 0.11f, openingHalf, 2.08f, 2.13f, i < 3 ? tiles : dark);
            arch.localRotation = Quaternion.Euler(0, 90, 0);
            if (i == 1 || i == 5)
                LightAt(section, "Tunnel service light", new Vector3(0, 3.01f, 0), new Color32(252, 203, 153, 255), 2.5f, 6);
            if (i == sectors)
                Block(section, "End of playable tunnel", 0, 2.2f, length / 2 - 0.25f, 5.20f, 4.4f, 0.26f, dark, true);
            previous = next;
        }
    }
}
