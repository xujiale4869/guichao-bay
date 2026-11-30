using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Deepsea
{
    public sealed partial class SeaCinematicLightingAndAtmosphereV37
    {
        readonly List<MeshRenderer> paintedCanopySourcesV45 = new List<MeshRenderer>(4);

        HashSet<int> BuildPaintedShoreSampleV45(Vector3 anchor, Func<Vector3, bool> isLighthouseCrown,
            List<MeshRenderer> coastal, List<MeshRenderer> native,
            List<(Vector3 pos, Quaternion rot, float scale, int tile)> upland,
            Mesh sourceLeaves, int courtyardGroup, int courtyardIndex)
        {
            var uplandReplaced = new HashSet<int>();
            if (!paintedHillsideV45 && Array.IndexOf(Environment.GetCommandLineArgs(), "-v45-painted-shore") < 0)
                return uplandReplaced;
            var material = Resources.Load<Material>("SeaAtmosphereV37/OptionCPaintedCanopy");
            if (material == null || material.mainTexture == null || !material.shader.isSupported)
            {
                Debug.LogError("Option C painted canopy material or atlas is missing.");
                return uplandReplaced;
            }

            float nearest = float.PositiveInfinity;
            int paintedUpland = -1;
            MeshRenderer heroRenderer = null;
            Bounds heroBounds = default;

            void ConsiderHero(Vector3 root, Bounds bounds, MeshRenderer renderer, int uplandIndex)
            {
                if (!isLighthouseCrown(root)) return;
                float distance = HorizontalDistanceSquared(root, anchor);
                if (distance >= nearest) return;
                nearest = distance;
                heroRenderer = renderer;
                heroBounds = bounds;
                paintedUpland = uplandIndex;
            }

            foreach (var renderer in coastal.Concat(native))
                ConsiderHero(renderer.bounds.center, renderer.bounds, renderer, -1);
            Bounds UplandCrownBounds(int index)
            {
                var tree = upland[index];
                var localBounds = sourceLeaves.bounds;
                var worldBounds = new Bounds(tree.pos + tree.rot * (localBounds.center * tree.scale), Vector3.zero);
                for (int corner = 0; corner < 8; corner++)
                {
                    var sign = new Vector3((corner & 1) == 0 ? -1 : 1,
                        (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1);
                    var local = localBounds.center + Vector3.Scale(localBounds.extents, sign);
                    worldBounds.Encapsulate(tree.pos + tree.rot * (local * tree.scale));
                }
                return worldBounds;
            }
            for (int i = 0; i < upland.Count; i++)
            {
                if (!isLighthouseCrown(upland[i].pos)) continue;
                ConsiderHero(upland[i].pos, UplandCrownBounds(i), null, i);
            }
            if (float.IsPositiveInfinity(nearest))
            {
                Debug.LogWarning("Option C painted canopy sample found no lighthouse maple.");
                return uplandReplaced;
            }

            var positions = new List<Vector3>(180);
            var uv = new List<Vector2>(180);
            var colors = new List<Color32>(180);
            var indices = new List<int>(480);

            void AddShelf(Bounds bounds, int tile, float x, float y, float z, float width, float yaw, byte shade)
            {
                float span = Mathf.Max(bounds.size.x, bounds.size.z);
                var rotation = Quaternion.Euler(0, yaw, 0);
                var right = rotation * Vector3.right;
                var forward = rotation * Vector3.forward;
                var slope = forward * .80f + Vector3.up * .60f;
                var center = bounds.center + right * (x * span) + forward * (z * span);
                center.y = Mathf.Lerp(bounds.min.y, bounds.max.y, y);
                float cardWidth = span * width;
                float cardHeight = cardWidth * .72f;
                int start = positions.Count;
                for (int row = 0; row < 3; row++)
                for (int column = 0; column < 3; column++)
                {
                    float u = column * .5f, v = row * .5f;
                    float curve = (1 - Mathf.Abs(u * 2 - 1)) * (1 - Mathf.Abs(v * 2 - 1));
                    var world = center + right * ((u - .5f) * cardWidth) +
                        slope * ((v - .5f) * cardHeight) + Vector3.up * (curve * cardHeight * .10f);
                    positions.Add(inlandScenery.InverseTransformPoint(world));
                    uv.Add(new Vector2(((tile & 1) + u) * .5f, ((tile < 2 ? 1 : 0) + v) * .5f));
                    colors.Add(new Color32(shade, shade, shade, 255));
                }
                for (int row = 0; row < 2; row++)
                for (int column = 0; column < 2; column++)
                {
                    int a = start + row * 3 + column;
                    indices.Add(a); indices.Add(a + 3); indices.Add(a + 1);
                    indices.Add(a + 1); indices.Add(a + 3); indices.Add(a + 4);
                }
            }

            // Several painted shelves share the live tree's crown volume and existing bark.
            const float viewYaw = -64;
            AddShelf(heroBounds, 1, -.14f, .25f, .09f, .93f, viewYaw - 10, 214);
            AddShelf(heroBounds, 1, .16f, .35f, -.12f, .80f, viewYaw + 16, 223);
            AddShelf(heroBounds, 0, -.15f, .56f, .03f, .95f, viewYaw - 8, 250);
            AddShelf(heroBounds, 1, .11f, .58f, .09f, .79f, viewYaw + 68, 235);
            AddShelf(heroBounds, 0, .04f, .77f, .02f, .81f, viewYaw + 13, 255);
            if (heroRenderer != null) paintedCanopySourcesV45.Add(heroRenderer);
            if (paintedUpland >= 0) uplandReplaced.Add(paintedUpland);

            bool IsCourtyard(MeshRenderer renderer) =>
                (courtyardGroup == 0 && coastal[courtyardIndex] == renderer) ||
                (courtyardGroup == 1 && native[courtyardIndex] == renderer);

            int greenIndex = 0;
            void AddGreenCrown(Bounds bounds)
            {
                float yaw = viewYaw + ((greenIndex++ * 17) % 61 - 17);
                AddShelf(bounds, 3, .06f, .30f, -.05f, .96f, yaw + 46, 223);
                AddShelf(bounds, 2, -.08f, .53f, .05f, .98f, yaw - 8, 243);
                AddShelf(bounds, 3, .10f, .72f, .03f, .84f, yaw + 13, 255);
            }

            int redCrowns = 1;
            void AddRedCrown(Bounds bounds, bool courtyard)
            {
                float width = courtyard ? .96f : .86f;
                AddShelf(bounds, 1, -.06f, .32f, .04f, width, viewYaw + 4f, 208);
                AddShelf(bounds, 0, -.15f, .56f, .02f, width, viewYaw - 12f, 237);
                AddShelf(bounds, 0, .11f, .72f, .02f, width * .88f, viewYaw + 36f, 251);
                redCrowns++;
            }

            if (paintedHillsideV45)
            {
                foreach (var renderer in coastal.Concat(native))
                {
                    if (renderer == heroRenderer || HillsideWeightV45(renderer.bounds.center) < .68f) continue;
                    bool courtyard = IsCourtyard(renderer);
                    if (courtyard || isLighthouseCrown(renderer.bounds.center)) AddRedCrown(renderer.bounds, courtyard);
                    else AddGreenCrown(renderer.bounds);
                    paintedCanopySourcesV45.Add(renderer);
                }
                for (int i = 0; i < upland.Count; i++)
                {
                    var root = upland[i].pos;
                    if (i == paintedUpland || HillsideWeightV45(root) < .68f) continue;
                    var bounds = UplandCrownBounds(i);
                    bool courtyard = courtyardGroup == 2 && courtyardIndex == i;
                    if (courtyard || isLighthouseCrown(root)) AddRedCrown(bounds, courtyard);
                    else AddGreenCrown(bounds);
                    uplandReplaced.Add(i);
                }
            }
            else
            {
                var forestEdge = anchor + new Vector3(-5f, 0, 3.5f);
                foreach (var renderer in coastal.Concat(native).Where(renderer =>
                    renderer != heroRenderer && !IsCourtyard(renderer) &&
                    !isLighthouseCrown(renderer.bounds.center) && renderer.bounds.center.x < anchor.x + 1f &&
                    HorizontalDistanceSquared(renderer.bounds.center, forestEdge) <= 15f * 15f)
                    .OrderBy(renderer => HorizontalDistanceSquared(renderer.bounds.center, forestEdge)).Take(3))
                {
                    AddGreenCrown(renderer.bounds);
                    paintedCanopySourcesV45.Add(renderer);
                }
            }

            var mesh = new Mesh { name = "Option C lighthouse painted crowns" };
            mesh.SetVertices(positions);
            mesh.SetUVs(0, uv);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateBounds();
            var owner = game.Group("Option C painted foliage sample", inlandScenery, Vector3.zero);
            AddRenderer(owner.gameObject, mesh, material);
            v40Assets.Add(mesh);
            Debug.Log($"V45_PAINTED_SHORE_READY hero={heroBounds.center:F1} redCrowns={redCrowns} greenCrowns={greenIndex} triangles={indices.Count / 3}");
            return uplandReplaced;
        }

        void SetPaintedShorePresentationV45(bool presented)
        {
            foreach (var renderer in paintedCanopySourcesV45)
                if (renderer != null) renderer.enabled = !presented;
        }
    }
}
