using System;
using System.Collections.Generic;
using UnityEngine;
using static Deepsea.SeaSeamlessWorldAndNauticalUIV29;

namespace Deepsea
{
    public sealed partial class SeaCinematicLightingAndAtmosphereV37
    {
        static readonly int HillsideRectIdV45 = Shader.PropertyToID("_OptionCHillsideRect");
        static readonly int HillsideMapIdV45 = Shader.PropertyToID("_OptionCHillsideMap");
        static readonly Rect HillsideBoundsV45 = Rect.MinMaxRect(-65f, -35f, -9f, 35f);
        bool paintedHillsideV45;
        Texture2D hillsideMapV45;
        List<Bounds> hillsideHouseFootingsV45;

        void PreparePaintedHillsideV45(List<Bounds> houses)
        {
            paintedHillsideV45 = Array.IndexOf(Environment.GetCommandLineArgs(), "-v45-painted-hillside") >= 0;
            if (paintedHillsideV45) hillsideHouseFootingsV45 = houses;
        }

        static float HillsideWeightV45(Vector3 point)
        {
            float edge = Mathf.Min(Mathf.Min(point.x - HillsideBoundsV45.xMin, HillsideBoundsV45.xMax - point.x),
                Mathf.Min(point.z - HillsideBoundsV45.yMin, HillsideBoundsV45.yMax - point.z));
            return BiomeRamp(0, 8, edge);
        }

        // Each ridge ends in the slope. These paths are independent, with no world-space tiling.
        static float RidgeStrokeV45(Vector3 point, float x, float z, float run, float bend,
            float width, float offset)
        {
            float along = (point.z - z) / run;
            float center = x + bend * (.72f * along + along * along) + offset;
            float bounded = 1f - BiomeRamp(.46f, 1f, Mathf.Abs(along));
            return bounded * (1f - BiomeRamp(width * .24f, width, Mathf.Abs(point.x - center)));
        }

        static Vector2 HillsideRidgesV45(Vector3 point, float offset = 0)
        {
            float upper = RidgeStrokeV45(point, -50.0f, -7f, 20f, 5.8f, 3.1f, offset);
            float middle = RidgeStrokeV45(point, -41.3f, 2f, 23f, -5.0f, 2.4f, offset);
            float lower = RidgeStrokeV45(point, -30.8f, -11f, 14f, 4.2f, 2.1f, offset);
            float northern = RidgeStrokeV45(point, -46.4f, 17f, 13f, 5.1f, 3.5f, offset);
            return new Vector2(Mathf.Max(upper, middle * .84f), Mathf.Max(lower * .79f, northern * .92f));
        }

        float HillsideClearanceV45(Vector3 point)
        {
            float distance = float.PositiveInfinity;
            foreach (var house in hillsideHouseFootingsV45)
                distance = Mathf.Min(distance, house.SqrDistance(point));
            float lighthouse = HorizontalDistanceSquared(point, lighthouseCenterV444);
            return Mathf.Min(BiomeRamp(1.5f * 1.5f, 4.2f * 4.2f, distance),
                BiomeRamp(2.8f * 2.8f, 5f * 5f, lighthouse));
        }

        float HillsideVisualLiftV45(Vector3 point, float normalY)
        {
            if (!paintedHillsideV45 || normalY < .64f) return 0;
            float weight = HillsideWeightV45(point);
            if (weight <= 0) return 0;
            var ridges = HillsideRidgesV45(point);
            return .17f * Mathf.Max(ridges.x, ridges.y) * weight * HillsideClearanceV45(point) *
                BiomeRamp(.64f, .89f, normalY);
        }

        bool HillsideHasTuftsV45(int x, int z, Color32 biome)
        {
            if (!paintedHillsideV45) return true;
            var point = new Vector3(MeadowMinX + (x+.5f) * MeadowStep, 0, MeadowMinZ + (z+.5f) * MeadowStep);
            float weight = HillsideWeightV45(point);
            if (weight <= 0) return true;
            var ridges = HillsideRidgesV45(point);
            float forest = biome.b / 255f;
            float clustered = Mathf.Max(Mathf.Max(ridges.x, ridges.y) * .84f,
                BiomeRamp(.32f, .63f, forest) * (1f - BiomeRamp(.73f, .89f, forest)) * .67f);
            float gaps = Mathf.PerlinNoise(point.x * .36f + 37f, point.z * .32f + 54f);
            float kept = Mathf.Max(clustered, .32f) * Mathf.Lerp(.80f, 1.15f, gaps);
            return Mathf.Lerp(1f, kept, weight) > .24f;
        }

        void BuildPaintedHillsideMapV45(List<Vector3> trees)
        {
            if (!paintedHillsideV45) return;
            const int size = 128;
            var pixels = new Color32[size * size];
            var localTrees = trees.FindAll(tree => HillsideBoundsV45.Contains(new Vector2(tree.x, tree.z)));
            int covered = 0;
            for (int row = 0; row < size; row++)
            for (int column = 0; column < size; column++)
            {
                var point = new Vector3(
                    Mathf.Lerp(HillsideBoundsV45.xMin, HillsideBoundsV45.xMax, (column+.5f)/size), 0,
                    Mathf.Lerp(HillsideBoundsV45.yMin, HillsideBoundsV45.yMax, (row+.5f)/size));
                float weight = HillsideWeightV45(point);
                float closestTree = float.PositiveInfinity;
                float canopy = 0;
                foreach (var tree in localTrees)
                {
                    // Extend the forest shade along the bank and overlap the individual crowns.
                    float d = HorizontalDistanceSquared(point, tree + new Vector3(-.8f, 0, -.9f));
                    closestTree = Mathf.Min(closestTree, d);
                    canopy += 1f - BiomeRamp(1.8f*1.8f, 5.4f*5.4f, d);
                }
                float open = HillsideClearanceV45(point);
                float bank = 1f - BiomeRamp(-53, -33, point.x + 2.3f * Mathf.Sin(point.z*.096f));
                float shade = Mathf.Clamp01(Mathf.Max(canopy * .59f, bank * .46f) * (.54f + .46f * open));
                var crown = HillsideRidgesV45(point);
                var lee = HillsideRidgesV45(point, -3.2f);
                float edge = Mathf.Clamp01(Mathf.Max(crown.x, crown.y) - .22f);
                float slope = Mathf.Clamp01(.45f + .65f * Mathf.Max(crown.x, crown.y) -
                    .46f * Mathf.Max(lee.x, lee.y));
                float groveRim = BiomeRamp(2.4f, 8.0f, closestTree) * (1f - BiomeRamp(19, 33, closestTree));
                float tuft = Mathf.Clamp01(Mathf.Max(edge, groveRim * .7f) * open);
                if (weight > .35f) covered++;
                pixels[row*size+column] = new Color(slope, shade, tuft, weight);
            }

            hillsideMapV45 = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
            {
                name = "Option C hillside pigments",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            hillsideMapV45.SetPixels32(pixels);
            hillsideMapV45.Apply(false, true);
            v40Assets.Add(hillsideMapV45);
            Debug.Log($"V45_PAINTED_HILLSIDE_READY trees={localTrees.Count} shadedTexels={covered} size={size}");
        }

        void SetPaintedHillsidePresentationV45(bool displayed)
        {
            if (hillsideMapV45 == null) return;
            if (!displayed)
            {
                Shader.SetGlobalVector(HillsideRectIdV45, Vector4.zero);
                Shader.SetGlobalTexture(HillsideMapIdV45, Texture2D.blackTexture);
                return;
            }
            Shader.SetGlobalTexture(HillsideMapIdV45, hillsideMapV45);
            Shader.SetGlobalVector(HillsideRectIdV45, new Vector4(HillsideBoundsV45.xMin,
                HillsideBoundsV45.yMin, 1f / HillsideBoundsV45.width, 1f / HillsideBoundsV45.height));
        }
    }
}
