using System.Collections.Generic;
using UnityEngine;
using static Deepsea.SeaSeamlessWorldAndNauticalUIV29;

namespace Deepsea
{
    public sealed partial class SeaCinematicLightingAndAtmosphereV37
    {
        internal const int VelvetShellCountV44 = 12;
        // The outer mesh retains the same heights as the matching inner shells.
        internal static readonly int[] OuterVelvetLayersV442 = { 11, 9, 8, 6, 5, 3, 2, 0 };
        const float MeadowMinX = -155f, MeadowMinZ = -165f, MeadowStep = .72f;
        const int ChunkCells = 24;
        static readonly int[] InnerVelvetLayers = { 11, 10, 9, 8, 7, 6, 5, 4, 3, 2, 1, 0 };
        static readonly int[] MediumVelvetLayers = { 8, 5, 2, 0 };
        static readonly int[] FarVelvetLayers = { 0 };
        static readonly int CoastWalkerIdV45 = Shader.PropertyToID("_CoastWalkerV45");
        float velvetThicknessV442;
        Material velvetFullMatV45, velvetFarMatV45;
        readonly Dictionary<MeshFilter,MeadowMeshes> meadowMeshes = new Dictionary<MeshFilter,MeadowMeshes>();

        struct MeadowMeshes
        {
            internal Mesh full, medium, far;
            internal MeshRenderer renderer;
            internal Bounds bounds;
            internal int baseVertexCount, bladeVertexCount;
        }

        struct BladeCellQuad
        {
            internal int sw, nw, ne, se, cellX, cellZ;
        }

        internal int ProtectedWoodSamplesV44 { get; private set; }
        internal Vector3 GoldenMeadowFocusV441 { get; private set; }
        internal float UplandLeafCardFractionV441 { get; private set; }
        internal int OuterMapleCountV442 { get; private set; }

        struct MeadowSample
        {
            internal bool ready;
            internal Vector3 root, normal;
            internal Color32 biome;
            internal float growth, feather;
        }

        struct MeadowSurface
        {
            internal float height;
            internal Vector3 normal;
            internal bool bareRock;
        }

        struct MeadowGrid
        {
            internal int columns, rows;
            internal RectInt core;
            internal MeadowSample[] samples;
            internal bool[] wood;
            internal float[] surfaceEdge;
            internal float?[] baseHeights;
            internal MeadowSurface[] surfaces;
            internal int grass, gold, raisedGrass;
            internal float bestFlowerWeight;

            internal int Index(int x, int z) => z*columns+x;
        }

        static int CoarseIndex(float world, float origin, bool upper)
        {
            float cells = (world-origin)/(MeadowStep*2);
            return 2*(upper ? Mathf.CeilToInt(cells) : Mathf.FloorToInt(cells));
        }

        void BuildVelvetMeadowV44(List<Bounds> exclusions, List<Vector3> trees,
            List<MeshFilter> woodWalkways, List<MeshFilter> stonePaths)
        {
            var material = Resources.Load<Material>("SeaAtmosphereV37/VelvetShellGrassV44");
            if (material == null || !material.shader.isSupported)
            {
                Debug.LogError("V44 velvet grass material is unavailable");
                return;
            }

            velvetThicknessV442 = material.GetFloat("_ShellThickness");
            if (!paintedHillsideV45)
            {
                material = new Material(material) { name = material.name + " Coastal Shells" };
                material.EnableKeyword("_MEADOW_SHELLS");
                material.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Back);
                v40Assets.Add(material);
            }
            velvetFullMatV45 = material;
            velvetFarMatV45 = new Material(material) { name = material.name + " FarBase" };
            velvetFarMatV45.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Back);
            velvetFarMatV45.EnableKeyword("_GRASS_BASE_ONLY");
            v40Assets.Add(velvetFarMatV45);

            // Include the authored eastern shore up to +48 m. The biome mask keeps
            // sand and open water out of the grass patches.
            var whole = new RectInt(0,0,CoarseIndex(48,MeadowMinX,true),CoarseIndex(175,MeadowMinZ,true));
            int left = CoarseIndex(-64,MeadowMinX,false), bottom = CoarseIndex(-64,MeadowMinZ,false);
            var core = new RectInt(left,bottom,CoarseIndex(14,MeadowMinX,true)-left,
                                   CoarseIndex(68,MeadowMinZ,true)-bottom);
            var grid = new MeadowGrid { columns=whole.width+1, rows=whole.height+1, core=core };
            grid.samples = new MeadowSample[grid.columns*grid.rows];
            grid.wood = new bool[grid.samples.Length];
            grid.surfaceEdge = new float[grid.samples.Length];
            grid.baseHeights = new float?[grid.samples.Length];
            grid.surfaces = new MeadowSurface[grid.samples.Length];
            CacheAuthoredMeadowSurfaces(grid);
            for (int i = 0; i < grid.surfaceEdge.Length; i++) grid.surfaceEdge[i] = 1f;
            // Protect the actual board tops, then feather the verge over another 0.78 m.
            foreach (var walkway in woodWalkways) MarkWalkableGrassEdge(walkway,grid,.22f,1.0f,true);
            foreach (var path in stonePaths) MarkWalkableGrassEdge(path,grid,0f,.65f,false);

            // The incoming bounds include a pad and a minimum size. Use the real stone
            // footing wherever it can be identified from the existing house hierarchy.
            foreach (Transform node in game.exterior.GetComponentsInChildren<Transform>())
            {
                if (!node.name.StartsWith("V31_NPC_House_", System.StringComparison.Ordinal)) continue;
                var skirt = node.Find("GroundedSeaStoneSkirt");
                if (skirt == null || !skirt.TryGetComponent<MeshRenderer>(out var renderer)) continue;
                var footing = renderer.bounds;
                int i = exclusions.FindIndex(box => box.center == footing.center);
                if (i < 0) continue;
                exclusions[i] = new Bounds(footing.center,
                    new Vector3(footing.size.x, 200f, footing.size.z));
            }

            var owner = game.Group("V40_InlandWindMeadow",inlandScenery,Vector3.zero);
            var inner = game.Group("V44_InnerIslandWindMeadow",owner,Vector3.zero);
            var outer = game.Group("V44_OuterIslandWindMeadow",owner,Vector3.zero);
            int innerTiles = 0, outerTiles = 0, innerFaces = 0, outerFaces = 0;
            BuildMeadowRegion(core,1,inner,material,ref grid,exclusions,trees,ref innerTiles,ref innerFaces);
            BuildMeadowRegion(new RectInt(0,0,whole.xMax,core.yMin),2,outer,material,ref grid,exclusions,trees,ref outerTiles,ref outerFaces);
            BuildMeadowRegion(new RectInt(0,core.yMax,whole.xMax,whole.yMax-core.yMax),2,outer,material,ref grid,exclusions,trees,ref outerTiles,ref outerFaces);
            BuildMeadowRegion(new RectInt(0,core.yMin,core.xMin,core.height),2,outer,material,ref grid,exclusions,trees,ref outerTiles,ref outerFaces);
            BuildMeadowRegion(new RectInt(core.xMax,core.yMin,whole.xMax-core.xMax,core.height),2,outer,material,ref grid,exclusions,trees,ref outerTiles,ref outerFaces);

            Debug.Log($"V442_MEADOW_READY innerTiles={innerTiles} outerTiles={outerTiles} innerFaces={innerFaces} " +
                      $"outerFaces={outerFaces} grass={grid.grass} gold={grid.gold} raisedGrass={grid.raisedGrass} " +
                      $"stairSamples={ProtectedWoodSamplesV44} outerMaples={OuterMapleCountV442}");
        }


        void BuildMeadowRegion(RectInt region, int stride, Transform parent, Material material, ref MeadowGrid grid,
            List<Bounds> exclusions, List<Vector3> trees, ref int tiles, ref int faces)
        {
            int chunk = ChunkCells*stride;
            for (int z = region.yMin; z < region.yMax; z += chunk)
            for (int x = region.xMin; x < region.xMax; x += chunk)
            {
                var tile = new RectInt(x,z,Mathf.Min(chunk,region.xMax-x),Mathf.Min(chunk,region.yMax-z));
                var meshes = BuildVelvetShellPatchV44(tile,stride,ref grid,exclusions,trees,out int indexCount);
                if (meshes.full == null) continue;
                var part = game.Group("Grass Tile "+x+" "+z,parent,Vector3.zero);
                AddRenderer(part.gameObject,meshes.full,material);
                meshes.renderer = part.GetComponent<MeshRenderer>();
                meshes.bounds = meshes.renderer.bounds;
                meadowMeshes.Add(part.GetComponent<MeshFilter>(),meshes);
                v40Assets.Add(meshes.full);
                v40Assets.Add(meshes.medium);
                v40Assets.Add(meshes.far);
                tiles++;
                faces += indexCount/3;
            }
        }

        void CacheAuthoredMeadowSurfaces(MeadowGrid grid)
        {
            // The authored green terraces and rock silhouettes are render meshes.
            // Rasterize their top surfaces once, independently of the navigation heightfield.
            foreach (var filter in game.world.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = filter.sharedMesh;
                if (mesh == null || !mesh.isReadable ||
                    !filter.TryGetComponent<MeshRenderer>(out var renderer) || !renderer.enabled)
                    continue;

                string name = filter.name;
                bool bareRock = name.Contains("Land_Rock") ||
                                name.StartsWith("EN_MapleFoot",System.StringComparison.Ordinal) ||
                                name.StartsWith("EN_MapleHeadland",System.StringComparison.Ordinal) ||
                                name.StartsWith("EN_Foreground_Rock_",System.StringComparison.Ordinal) ||
                                name.StartsWith("EN_FineShore_LOD",System.StringComparison.Ordinal) ||
                                name.Contains("CoastRock") || name.Contains("OuterBarrier");
                bool terrace = (IsEcoSubstrate(name) || IsEcoMound(name)) &&
                               mesh.name.EndsWith("_V30_Eco",System.StringComparison.Ordinal);
                if (!bareRock && !terrace) continue;
                if (name.EndsWith("_LOD1",System.StringComparison.Ordinal) ||
                    name.EndsWith("_LOD2",System.StringComparison.Ordinal) ||
                    name.EndsWith("_LOD3",System.StringComparison.Ordinal)) continue;

                var vertices = mesh.vertices;
                for (int i = 0; i < vertices.Length; i++)
                    vertices[i] = filter.transform.TransformPoint(vertices[i]);

                for (int slot = 0; slot < mesh.subMeshCount; slot++)
                {
                    if (mesh.GetTopology(slot) != MeshTopology.Triangles) continue;
                    var triangles = mesh.GetTriangles(slot);
                    for (int i = 0; i < triangles.Length; i += 3)
                        RasterMeadowSurface(grid,vertices[triangles[i]],vertices[triangles[i+1]],
                                            vertices[triangles[i+2]],bareRock);
                }
            }
        }

        static void RasterMeadowSurface(MeadowGrid grid, Vector3 a, Vector3 b, Vector3 c, bool bareRock)
        {
            Vector3 ab = b-a, ac = c-a;
            Vector3 normal = Vector3.Cross(ab,ac);
            if (normal.y <= .0001f || Mathf.Max(a.y,b.y,c.y) <= SeaLifeRuntime.Sea+.24f) return;

            int left = Mathf.Max(0,Mathf.CeilToInt((Mathf.Min(a.x,b.x,c.x)-MeadowMinX)/MeadowStep));
            int right = Mathf.Min(grid.columns-1,Mathf.FloorToInt((Mathf.Max(a.x,b.x,c.x)-MeadowMinX)/MeadowStep));
            int bottom = Mathf.Max(0,Mathf.CeilToInt((Mathf.Min(a.z,b.z,c.z)-MeadowMinZ)/MeadowStep));
            int top = Mathf.Min(grid.rows-1,Mathf.FloorToInt((Mathf.Max(a.z,b.z,c.z)-MeadowMinZ)/MeadowStep));
            if (left > right || bottom > top) return;

            float inverseArea = -1/normal.y;
            normal.Normalize();
            for (int row = bottom; row <= top; row++)
            for (int column = left; column <= right; column++)
            {
                float dx = MeadowMinX+column*MeadowStep-a.x;
                float dz = MeadowMinZ+row*MeadowStep-a.z;
                float u = (dx*ac.z-dz*ac.x)*inverseArea;
                float v = (ab.x*dz-ab.z*dx)*inverseArea;
                if (u < -.0001f || v < -.0001f || u+v > 1.0001f) continue;

                float height = a.y+u*ab.y+v*ac.y;
                ref var surface = ref grid.surfaces[grid.Index(column,row)];
                if (surface.normal.y != 0 && height <= surface.height) continue;
                surface = new MeadowSurface { height=height, normal=normal, bareRock=bareRock };
            }
        }

        float MeadowBaseHeight(int column, int row, MeadowGrid grid)
        {
            int index = grid.Index(column,row);
            if (grid.baseHeights[index] is float height) return height;
            height = coast.HeightAt(MeadowMinX+column*MeadowStep,MeadowMinZ+row*MeadowStep);
            grid.baseHeights[index] = height;
            return height;
        }

        float VisibleMeadowHeight(int column, int row, MeadowGrid grid)
        {
            column = Mathf.Clamp(column,0,grid.columns-1);
            row = Mathf.Clamp(row,0,grid.rows-1);
            float ground = MeadowBaseHeight(column,row,grid);
            var surface = grid.surfaces[grid.Index(column,row)];
            return surface.normal.y > 0 && !surface.bareRock ? Mathf.Max(ground,surface.height) : ground;
        }

        int SampleMeadow(int ix, int iz, ref MeadowGrid grid, List<Bounds> exclusions, List<Vector3> trees)
        {
            int index = grid.Index(ix,iz);
            ref var sample = ref grid.samples[index];
            if (sample.ready) return index;
            sample.ready = true;

            float x = MeadowMinX+ix*MeadowStep, z = MeadowMinZ+iz*MeadowStep;
            float y = MeadowBaseHeight(ix,iz,grid);
            var root = new Vector3(x,y+.008f,z);
            sample.root = inlandScenery.InverseTransformPoint(root);
            sample.normal = Vector3.up;
            float sea = SeaLifeRuntime.Sea;
            var surface = grid.surfaces[index];
            bool authored = surface.normal.y > 0 && surface.height >= y-.08f;
            bool raisedGreen = authored && !surface.bareRock;
            float visibleY = authored ? Mathf.Max(y,surface.height) : coast.GrassHeightAt(x,z);
            if (visibleY < sea+.24f) return index;

            float rockRelief = raisedGreen ? 0 : visibleY-y;
            float shoulder = 0;
            if (rockRelief > .45f && rockRelief < 1.25f)
            {
                float slope = authored ? surface.normal.y : GrassNormal(x,z).y;
                shoulder = BiomeRamp(.72f,.92f,slope)*(1-BiomeRamp(.80f,1.25f,rockRelief));
            }

            float groundY = visibleY - rockRelief*BiomeRamp(.45f,1.05f,rockRelief)*(1-shoulder);
            if (groundY < sea+.24f) return index;
            bool raisedSurface = raisedGreen && groundY-y > .35f;
            root.y = groundY+.008f;
            sample.root = inlandScenery.InverseTransformPoint(root);
            var biome = coast.CoastBiomeAt(x,z,groundY);
            // A zero biome weight includes dry beach and water. Keep that boundary,
            // but retain low positive weights on the bank and the shore approach.
            if (biome.x <= 0f) return index;
            float meadowWeight = Mathf.Lerp(biome.x, Mathf.Sqrt(biome.x),
                BiomeRamp(sea+.50f, sea+1.18f, groundY));
            if (grid.wood[index])
            {
                ProtectedWoodSamplesV44++;
                return index;
            }
            float lighthouseDistance = Mathf.Sqrt(HorizontalDistanceSquared(root,lighthouseCenterV444));
            if (lighthouseDistance <= lighthouseRadiusV444) return index;
            float lighthouseEdge = BiomeRamp(lighthouseRadiusV444,lighthouseRadiusV444+.78f,lighthouseDistance);
            float nearestStructure = float.PositiveInfinity;
            foreach (var box in exclusions)
            {
                if (box.Contains(root)) return index;
                nearestStructure = Mathf.Min(nearestStructure,box.SqrDistance(root));
            }
            float structureEdge = Mathf.Min(lighthouseEdge,BiomeRamp(0f,.80f,Mathf.Sqrt(nearestStructure)));
            float edgeFactor = Mathf.Min(structureEdge,grid.surfaceEdge[index]);
            if (edgeFactor <= 0) return index;

            float runX = VisibleMeadowHeight(ix+1,iz,grid)-VisibleMeadowHeight(ix-1,iz,grid);
            float runZ = VisibleMeadowHeight(ix,iz+1,grid)-VisibleMeadowHeight(ix,iz-1,grid);
            var normal = new Vector3(-runX,2*MeadowStep,-runZ).normalized;
            if (raisedGreen)
                normal = Vector3.Slerp(normal,surface.normal,.35f);
            sample.normal = inlandScenery.InverseTransformDirection(normal);
            if (paintedHillsideV45 && !authored)
            {
                root.y += HillsideVisualLiftV45(root, normal.y) * BiomeRamp(.40f,.83f,biome.x);
                sample.root = inlandScenery.InverseTransformPoint(root);
            }
            float nearestTree = float.PositiveInfinity;
            foreach (var tree in trees)
                nearestTree = Mathf.Min(nearestTree,HorizontalDistanceSquared(tree,root));

            float rockClearance = 1-BiomeRamp(.45f,1.25f,rockRelief)*(1-shoulder);
            if (authored && surface.bareRock)
                rockClearance *= .52f*BiomeRamp(.78f,.95f,surface.normal.y);
            float trunkEdge = Mathf.Lerp(.48f,1f,BiomeRamp(.04f,.42f,nearestTree));
            float grass = meadowWeight * BiomeRamp(.10f,.36f,normal.y) * trunkEdge *
                          rockClearance * Mathf.Sqrt(edgeFactor);
            if (grass < .012f) return index;

            float forest = Mathf.Max(biome.y*.75f,(1-BiomeRamp(2,34,nearestTree))*.85f);
            float band = .5f+.34f*Mathf.Sin(x*.12f-z*.095f+.8f)+.16f*Mathf.Cos(z*.15f+x*.08f);
            float clearing = BiomeRamp(28,50,nearestTree) * (1-.35f*BiomeRamp(.60f,.98f,biome.y));
            float villageDistance = HorizontalDistanceSquared(root,new Vector3(-31,0,1));
            // At the shore, introduced grass joins the existing green dune cover.
            float gold = clearing * BiomeRamp(.22f,.69f,grass) * BiomeRamp(.13f,.53f,band) *
                         BiomeRamp(sea+1.4f,sea+2.8f,y) * (1-BiomeRamp(2704,10700,villageDistance)) *
                         (1-BiomeRamp(.28f,.70f,rockRelief)) * edgeFactor;
            float growth = .88f+.24f*Mathf.Sin(x*.21f-z*.18f)+gold*.08f;
            float trunkHeight = Mathf.Lerp(.55f,1f,BiomeRamp(.04f,.45f,nearestTree));
            sample.feather = Mathf.Min(edgeFactor, rockClearance);
            sample.growth = Mathf.Clamp(growth*trunkHeight, .23f, 1.18f) * sample.feather;
            int seamDistance = Mathf.Min(Mathf.Min(ix-grid.core.xMin,grid.core.xMax-ix),
                                         Mathf.Min(iz-grid.core.yMin,grid.core.yMax-iz));
            sample.biome = new Color(grass,gold,forest,BiomeRamp(0,6,seamDistance));
            grid.grass++;
            if (raisedSurface) grid.raisedGrass++;
            if (gold > .35f) grid.gold++;

            if (gold > grid.bestFlowerWeight)
            {
                float structureGap = float.PositiveInfinity;
                foreach (var box in exclusions)
                    if (box.size.x >= 3.5f) structureGap = Mathf.Min(structureGap,box.SqrDistance(root));
                float score = gold * BiomeRamp(4,36,structureGap);
                if (score > grid.bestFlowerWeight)
                {
                    grid.bestFlowerWeight = score;
                    GoldenMeadowFocusV441 = root;
                }
            }
            return index;
        }


        MeadowMeshes BuildVelvetShellPatchV44(RectInt tile, int stride, ref MeadowGrid grid,
            List<Bounds> exclusions, List<Vector3> trees, out int indexCount)
        {
            var samples = grid.samples;
            var layerSamples = new List<int>();
            var indices = new List<int>();
            var bladeQuads = new List<BladeCellQuad>(ChunkCells * ChunkCells);
            var mapped = new Dictionary<int,int>();

            int Vertex(int source)
            {
                if (mapped.TryGetValue(source,out int vertex)) return vertex;
                vertex = layerSamples.Count;
                layerSamples.Add(source);
                mapped.Add(source,vertex);
                return vertex;
            }

            void Triangle(int a, int b, int c)
            {
                indices.Add(Vertex(a));
                indices.Add(Vertex(b));
                indices.Add(Vertex(c));
            }

            void StitchEdge(int center, int first, int midpoint, int last)
            {
                if (midpoint < 0) Triangle(center,first,last);
                else
                {
                    Triangle(center,first,midpoint);
                    Triangle(center,midpoint,last);
                }
            }

            RectInt core = grid.core;
            for (int z = tile.yMin; z < tile.yMax; z += stride)
            for (int x = tile.xMin; x < tile.xMax; x += stride)
            {
                int x1 = x+stride, z1 = z+stride;
                int sw = SampleMeadow(x,z,ref grid,exclusions,trees);
                int nw = SampleMeadow(x,z1,ref grid,exclusions,trees);
                int ne = SampleMeadow(x1,z1,ref grid,exclusions,trees);
                int se = SampleMeadow(x1,z,ref grid,exclusions,trees);

                bool joinsX = stride == 2 && z >= core.yMin && z1 <= core.yMax;
                bool joinsZ = stride == 2 && x >= core.xMin && x1 <= core.xMax;
                int west = joinsX && x == core.xMax ? SampleMeadow(x,z+1,ref grid,exclusions,trees) : -1;
                int north = joinsZ && z1 == core.yMin ? SampleMeadow(x+1,z1,ref grid,exclusions,trees) : -1;
                int east = joinsX && x1 == core.xMin ? SampleMeadow(x1,z+1,ref grid,exclusions,trees) : -1;
                int south = joinsZ && z == core.yMax ? SampleMeadow(x+1,z,ref grid,exclusions,trees) : -1;

                byte maxR = samples[sw].biome.r;
                if (samples[nw].biome.r > maxR) maxR = samples[nw].biome.r;
                if (samples[ne].biome.r > maxR) maxR = samples[ne].biome.r;
                if (samples[se].biome.r > maxR) maxR = samples[se].biome.r;

                if (maxR == 0 &&
                    (west < 0 || samples[west].biome.r == 0) &&
                    (north < 0 || samples[north].biome.r == 0) &&
                    (east < 0 || samples[east].biome.r == 0) &&
                    (south < 0 || samples[south].biome.r == 0)) continue;

                if (paintedHillsideV45 && maxR >= 16 && HillsideHasTuftsV45(x,z,samples[sw].biome))
                    bladeQuads.Add(new BladeCellQuad { sw=sw, nw=nw, ne=ne, se=se, cellX=x, cellZ=z });

                if (west < 0 && north < 0 && east < 0 && south < 0)
                {
                    Triangle(sw,nw,ne);
                    Triangle(sw,ne,se);
                    continue;
                }

                // The shared edge uses the inner grid's exact midpoint and deformation inputs.
                int center = SampleMeadow(x+1,z+1,ref grid,exclusions,trees);
                StitchEdge(center,sw,west,nw);
                StitchEdge(center,nw,north,ne);
                StitchEdge(center,ne,east,se);
                StitchEdge(center,se,south,sw);
            }

            indexCount = 0;
            if (indices.Count == 0) return default;

            if (!paintedHillsideV45)
            {
                var layers = stride == 1 ? InnerVelvetLayers : OuterVelvetLayersV442;
                var fullShells = CreateCurvedBladeMeadowMesh("Full Velvet Shells", samples, layerSamples, indices,
                    bladeQuads, 0, 1f, out int baseCount, out int shellCount, layers);
                var mediumShells = CreateCurvedBladeMeadowMesh("Medium Velvet Shells", samples, layerSamples, indices,
                    bladeQuads, 0, 1f, out _, out _, MediumVelvetLayers);
                var farShells = CreateCurvedBladeMeadowMesh("Distant Meadow Base", samples, layerSamples, indices,
                    bladeQuads, 0, 1f, out _, out _, FarVelvetLayers);
                indexCount = (int)fullShells.GetIndexCount(0);
                return new MeadowMeshes
                {
                    full=fullShells, medium=mediumShells, far=farShells,
                    baseVertexCount=baseCount, bladeVertexCount=shellCount
                };
            }

            int fullBladesPerCell = stride == 1 ? 4 : 3;
            int mediumBladesPerCell = 2;
            var full = CreateCurvedBladeMeadowMesh("Full Velvet Tuft Grass",samples,layerSamples,indices,
                bladeQuads,fullBladesPerCell,stride == 1 ? 1.0f : 1.66f,out int baseVerts,out int fullBladeVerts);
            var medium = CreateCurvedBladeMeadowMesh("Medium Velvet Tuft Grass",samples,layerSamples,indices,
                bladeQuads,mediumBladesPerCell,stride == 1 ? 1.38f : 1.88f,out _,out _);
            var far = CreateCurvedBladeMeadowMesh("Distant Meadow Base",samples,layerSamples,indices,
                bladeQuads,0,1.0f,out _,out _);
            indexCount = full.triangles.Length;
            return new MeadowMeshes
            {
                full=full, medium=medium, far=far,
                baseVertexCount=baseVerts, bladeVertexCount=fullBladeVerts
            };
        }

        static uint HashMeadowBlade(int x, int z, int k)
        {
            uint h = (uint)(x * 374761393 + z * 668265263 + k * 1442695041);
            h = (h ^ (h >> 13)) * 1274126177u;
            return h ^ (h >> 16);
        }

        static float HashUnit(uint state, int shift) => ((state >> shift) & 0xFFFFu) / 65535f;

        static Mesh CreateCurvedBladeMeadowMesh(string label, MeadowSample[] samples, List<int> baseSamples,
            List<int> baseIndices, List<BladeCellQuad> quads, int bladesPerQuad,
            float widthMultiplier, out int baseVertCount, out int bladeVertCount, int[] shellLayers = null)
        {
            const int vertsPerTuft = 6;
            const int trisPerTuft = 4;
            int maxVerts = baseSamples.Count + quads.Count * bladesPerQuad * vertsPerTuft;
            int maxIndices = baseIndices.Count + quads.Count * bladesPerQuad * trisPerTuft * 3;

            var positions = new List<Vector3>(maxVerts);
            var normals = new List<Vector3>(maxVerts);
            var tangents = new List<Vector4>(maxVerts);
            var uv = new List<Vector2>(maxVerts);
            var colors = new List<Color32>(maxVerts);
            var triangles = new List<int>(maxIndices);

            // 1. Stitched ground-hugging meadow base (uv.x == 0)
            for (int i = 0; i < baseSamples.Count; i++)
            {
                var sample = samples[baseSamples[i]];
                positions.Add(sample.root);
                normals.Add(sample.normal);
                tangents.Add(new Vector4(0f, sample.feather, 0f, 0f));
                uv.Add(new Vector2(0f, sample.growth));
                colors.Add(sample.biome);
            }
            ClipMeadowBaseV45(baseIndices, positions, normals, tangents, uv, colors, triangles);
            baseVertCount = positions.Count;
            if (shellLayers != null && shellLayers.Length > 1)
                AddMeadowShellsV444(shellLayers, positions, normals, tangents, uv, colors, triangles);

            // 2. Wide overlapping Ghibli velvet tuft cushions (uv.x in (0..1], uv.y in {-1, +1})
            if (bladesPerQuad > 0)
            {
                for (int q = 0; q < quads.Count; q++)
                {
                    var quad = quads[q];
                    var sSW = samples[quad.sw];
                    var sNW = samples[quad.nw];
                    var sNE = samples[quad.ne];
                    var sSE = samples[quad.se];
                    byte minR = sSW.biome.r;
                    if (sNW.biome.r < minR) minR = sNW.biome.r;
                    if (sNE.biome.r < minR) minR = sNE.biome.r;
                    if (sSE.biome.r < minR) minR = sSE.biome.r;
                    float minCovByte = minR == 0 ? 32f : 22f;

                    float clumpWave = 0.94f + 0.20f * Mathf.Sin(quad.cellX * 0.36f + Mathf.Cos(quad.cellZ * 0.32f) * 1.6f);

                    for (int b = 0; b < bladesPerQuad; b++)
                    {
                        uint h1 = HashMeadowBlade(quad.cellX, quad.cellZ, b * 2 + 1);
                        uint h2 = HashMeadowBlade(quad.cellX, quad.cellZ, b * 2 + 2);
                        float u = ((b & 1) * 0.5f + HashUnit(h1, 0) * 0.5f);
                        float v = (((b >> 1) / (float)Mathf.Max(1, (bladesPerQuad + 1) / 2)) + HashUnit(h1, 16) * 0.42f) % 1f;
                        u = Mathf.Clamp(u, 0.06f, 0.94f);
                        v = Mathf.Clamp(v, 0.06f, 0.94f);

                        float covBottom = Mathf.Lerp(sSW.biome.r, sSE.biome.r, u);
                        float covTop = Mathf.Lerp(sNW.biome.r, sNE.biome.r, u);
                        float covByte = Mathf.Lerp(covBottom, covTop, v);
                        if (covByte < minCovByte) continue;

                        Vector3 root = Vector3.Lerp(Vector3.Lerp(sSW.root, sSE.root, u), Vector3.Lerp(sNW.root, sNE.root, u), v);
                        Vector3 norm = Vector3.Lerp(Vector3.Lerp(sSW.normal, sSE.normal, u), Vector3.Lerp(sNW.normal, sNE.normal, u), v).normalized;
                        float growth = Mathf.Lerp(Mathf.Lerp(sSW.growth, sSE.growth, u), Mathf.Lerp(sNW.growth, sNE.growth, u), v);
                        if (minR == 0) growth *= Mathf.Lerp(0.36f, 1f, Mathf.InverseLerp(32f, 165f, covByte));

                        float goldByte = Mathf.Lerp(Mathf.Lerp(sSW.biome.g, sSE.biome.g, u), Mathf.Lerp(sNW.biome.g, sNE.biome.g, u), v);
                        float forestByte = Mathf.Lerp(Mathf.Lerp(sSW.biome.b, sSE.biome.b, u), Mathf.Lerp(sNW.biome.b, sNE.biome.b, u), v);
                        var biome = new Color32((byte)Mathf.RoundToInt(covByte), (byte)Mathf.RoundToInt(goldByte), (byte)Mathf.RoundToInt(forestByte), 255);

                        float yaw = (HashUnit(h2, 0) * 2f - 1f) * Mathf.PI;
                        float seed = HashUnit(h2, 16);
                        float tuft = clumpWave * Mathf.Lerp(0.88f, 1.18f, seed);
                        float outerLenBoost = widthMultiplier > 1.5f ? 1.14f : 1.0f;
                        float bladeLen = Mathf.Clamp((0.38f + 0.16f * seed) * growth * tuft * outerLenBoost, 0.14f, 0.64f);
                        float edgeWidthScale = minR == 0 ? Mathf.Lerp(0.76f, 1f, Mathf.InverseLerp(32f, 140f, covByte)) : 1f;
                        float halfWidth = (0.24f + 0.07f * HashUnit(h1, 8)) * widthMultiplier * edgeWidthScale * Mathf.Lerp(0.88f, 1.06f, growth);

                        int v0 = positions.Count;
                        if (bladesPerQuad <= 2)
                        {
                            AddBladePair(positions, normals, tangents, uv, colors, root, norm, yaw, halfWidth, bladeLen, seed, 0.002f, biome);
                            AddBladePair(positions, normals, tangents, uv, colors, root, norm, yaw, halfWidth * 0.90f, bladeLen, seed, 1.00f, biome);
                            triangles.Add(v0 + 0); triangles.Add(v0 + 2); triangles.Add(v0 + 1);
                            triangles.Add(v0 + 1); triangles.Add(v0 + 2); triangles.Add(v0 + 3);
                        }
                        else
                        {
                            AddBladePair(positions, normals, tangents, uv, colors, root, norm, yaw, halfWidth, bladeLen, seed, 0.002f, biome);
                            AddBladePair(positions, normals, tangents, uv, colors, root, norm, yaw, halfWidth * 0.96f, bladeLen, seed, 0.50f, biome);
                            AddBladePair(positions, normals, tangents, uv, colors, root, norm, yaw, halfWidth * 0.88f, bladeLen, seed, 1.00f, biome);

                            triangles.Add(v0 + 0); triangles.Add(v0 + 2); triangles.Add(v0 + 1);
                            triangles.Add(v0 + 1); triangles.Add(v0 + 2); triangles.Add(v0 + 3);
                            triangles.Add(v0 + 2); triangles.Add(v0 + 4); triangles.Add(v0 + 3);
                            triangles.Add(v0 + 3); triangles.Add(v0 + 4); triangles.Add(v0 + 5);
                        }
                    }
                }
            }

            bladeVertCount = positions.Count - baseVertCount;
            var mesh = new Mesh
            {
                name = label,
                indexFormat = positions.Count > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16
            };
            mesh.SetVertices(positions);
            mesh.SetNormals(normals);
            mesh.SetTangents(tangents);
            mesh.SetUVs(0, uv);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            var bounds = mesh.bounds;
            bounds.Expand(2.8f);
            mesh.bounds = bounds;
            return mesh;
        }

        static void AddMeadowShellsV444(int[] layers, List<Vector3> positions, List<Vector3> normals,
            List<Vector4> tangents, List<Vector2> uv, List<Color32> colors, List<int> triangles)
        {
            int baseVertices = positions.Count;
            var baseTriangles = triangles.ToArray();
            triangles.Clear();
            foreach (int layer in layers)
            {
                if (layer == 0) break;
                int offset = positions.Count;
                float height = layer / (VelvetShellCountV44 - 1f);
                for (int i = 0; i < baseVertices; i++)
                {
                    positions.Add(positions[i]);
                    normals.Add(normals[i]);
                    tangents.Add(tangents[i]);
                    uv.Add(new Vector2(height, uv[i].y));
                    colors.Add(colors[i]);
                }
                // Keep the opaque top-to-bottom order while the base vertices remain first.
                foreach (int index in baseTriangles) triangles.Add(offset + index);
            }
            triangles.AddRange(baseTriangles);
        }

        static void ClipMeadowBaseV45(List<int> source, List<Vector3> positions, List<Vector3> normals,
            List<Vector4> tangents, List<Vector2> uv, List<Color32> colors, List<int> triangles)
        {
            // Trace the existing coverage field so sand, paths and rocks keep an opaque base pass.
            var margins = new float[positions.Count];
            for (int i = 0; i < margins.Length; i++)
            {
                var p = positions[i];
                float limit = 20f + 4f * Mathf.Sin(p.x * 1.31f + p.z * .84f);
                margins[i] = colors[i].r - limit;
            }
            var edges = new Dictionary<(int, int), int>();
            int Intersection(int a, int b)
            {
                var key = (Mathf.Min(a, b), Mathf.Max(a, b));
                if (edges.TryGetValue(key, out int index)) return index;
                float t = margins[key.Item1] / (margins[key.Item1] - margins[key.Item2]);
                int first = key.Item1, second = key.Item2;
                index = positions.Count;
                positions.Add(Vector3.Lerp(positions[first], positions[second], t));
                normals.Add(Vector3.Lerp(normals[first], normals[second], t).normalized);
                tangents.Add(Vector4.Lerp(tangents[first], tangents[second], t));
                uv.Add(Vector2.Lerp(uv[first], uv[second], t));
                colors.Add(Color32.Lerp(colors[first], colors[second], t));
                edges.Add(key, index);
                return index;
            }

            var polygon = new int[4];
            for (int i = 0; i < source.Count; i += 3)
            {
                int count = 0;
                int previous = source[i + 2];
                for (int corner = 0; corner < 3; corner++)
                {
                    int current = source[i + corner];
                    bool inside = margins[current] >= 0;
                    if (inside != (margins[previous] >= 0))
                        polygon[count++] = Intersection(previous, current);
                    if (inside) polygon[count++] = current;
                    previous = current;
                }
                for (int corner = 1; corner + 1 < count; corner++)
                {
                    triangles.Add(polygon[0]);
                    triangles.Add(polygon[corner]);
                    triangles.Add(polygon[corner + 1]);
                }
            }
        }

        static void AddBladePair(List<Vector3> positions, List<Vector3> normals, List<Vector4> tangents,
            List<Vector2> uv, List<Color32> colors, Vector3 root, Vector3 norm, float yaw, float halfWidth,
            float bladeLen, float seed, float h, Color32 biome)
        {
            positions.Add(root);
            normals.Add(norm);
            tangents.Add(new Vector4(yaw, -halfWidth, bladeLen, seed));
            uv.Add(new Vector2(h, -1f));
            colors.Add(biome);

            positions.Add(root);
            normals.Add(norm);
            tangents.Add(new Vector4(yaw, halfWidth, bladeLen, seed));
            uv.Add(new Vector2(h, 1f));
            colors.Add(biome);
        }

        internal Mesh FullGrassMeshV442(MeshFilter filter) => meadowMeshes.TryGetValue(filter,out var meshes) ? meshes.full : null;

        internal bool TryGetMeadowCountsV45(MeshFilter filter, out int baseVerts, out int bladeVerts)
        {
            if (meadowMeshes.TryGetValue(filter, out var meshes))
            {
                baseVerts = meshes.baseVertexCount;
                bladeVerts = meshes.bladeVertexCount;
                return true;
            }
            baseVerts = bladeVerts = 0;
            return false;
        }

        void RefreshVelvetMeshesV442()
        {
            if (game.OnFoot && game.walker != null)
            {
                var wp = game.walker.position;
                Shader.SetGlobalVector(CoastWalkerIdV45, new Vector4(wp.x, wp.y, wp.z, 1f));
            }
            else
            {
                Shader.SetGlobalVector(CoastWalkerIdV45, Vector4.zero);
            }

            var camera = game.view;
            GeometryUtility.CalculateFrustumPlanes(camera, cameraFrustum);
            var forward = camera.transform.forward;
            var depthAxes = new Vector3(Mathf.Abs(forward.x),Mathf.Abs(forward.y),Mathf.Abs(forward.z));
            var position = camera.transform.position;
            bool orthographic = camera.orthographic;
            float orthoSize = camera.orthographicSize;
            float lodFactor = bay != null && bay.godBuildMode ? .22f : .38f;
            float projectedHeight = camera.pixelHeight*Mathf.Abs(camera.projectionMatrix.m11)*.5f*lodFactor;

            foreach (var entry in meadowMeshes)
            {
                var meshes = entry.Value;
                if (!GeometryUtility.TestPlanesAABB(cameraFrustum, meshes.bounds))
                {
                    if (entry.Key.sharedMesh != meshes.far) entry.Key.sharedMesh = meshes.far;
                    if (meshes.renderer != null && velvetFarMatV45 != null && meshes.renderer.sharedMaterial != velvetFarMatV45)
                        meshes.renderer.sharedMaterial = velvetFarMatV45;
                    continue;
                }

                Mesh selected;
                if (orthographic)
                {
                    bool buildView = bay != null && bay.godBuildMode;
                    selected = buildView
                        ? (orthoSize <= 33.5f ? meshes.full : orthoSize <= 40.5f ? meshes.medium : meshes.far)
                        : (orthoSize <= 44.5f ? meshes.full : meshes.medium);
                }
                else
                {
                    float nearestDepth = Vector3.Dot(meshes.bounds.center-position,forward) -
                                         Vector3.Dot(meshes.bounds.extents,depthAxes);
                    float pixels = projectedHeight/Mathf.Max(1f,nearestDepth);
                    selected = pixels < 20.0f ? meshes.far : pixels < 28.5f ? meshes.medium : meshes.full;
                }
                if (entry.Key.sharedMesh != selected) entry.Key.sharedMesh = selected;
                if (meshes.renderer != null && velvetFarMatV45 != null)
                {
                    var targetMat = selected == meshes.far ? velvetFarMatV45 : velvetFullMatV45;
                    if (meshes.renderer.sharedMaterial != targetMat) meshes.renderer.sharedMaterial = targetMat;
                }
            }
        }

        static void MarkWalkableGrassEdge(MeshFilter surface, MeadowGrid grid, float hardMargin, float softMargin, bool wood)
        {
            if (surface.sharedMesh == null) return;
            var vertices = surface.sharedMesh.vertices;
            var triangles = surface.sharedMesh.triangles;
            for (int i = 0; i < vertices.Length; i++) vertices[i] = surface.transform.TransformPoint(vertices[i]);

            float hardSquared = hardMargin*hardMargin, softSquared = softMargin*softMargin;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                var a = vertices[triangles[i]];
                var b = vertices[triangles[i+1]];
                var c = vertices[triangles[i+2]];
                if (Vector3.Cross(b-a,c-a).y <= .008f ||
                    Mathf.Max(a.y,b.y,c.y) < SeaLifeRuntime.Sea+.08f) continue;

                int left = Mathf.Max(0,Mathf.CeilToInt((Mathf.Min(a.x,b.x,c.x)-softMargin-MeadowMinX)/MeadowStep));
                int right = Mathf.Min(grid.columns-1,Mathf.FloorToInt((Mathf.Max(a.x,b.x,c.x)+softMargin-MeadowMinX)/MeadowStep));
                int bottom = Mathf.Max(0,Mathf.CeilToInt((Mathf.Min(a.z,b.z,c.z)-softMargin-MeadowMinZ)/MeadowStep));
                int top = Mathf.Min(grid.rows-1,Mathf.FloorToInt((Mathf.Max(a.z,b.z,c.z)+softMargin-MeadowMinZ)/MeadowStep));
                var axz = new Vector2(a.x,a.z);
                var bxz = new Vector2(b.x,b.z);
                var cxz = new Vector2(c.x,c.z);
                for (int row = bottom; row <= top; row++)
                for (int column = left; column <= right; column++)
                {
                    var p = new Vector2(MeadowMinX+column*MeadowStep,MeadowMinZ+row*MeadowStep);
                    float squared = FootprintDistanceSquared(p,axz,bxz,cxz);
                    if (squared >= softSquared) continue;
                    int index = grid.Index(column,row);
                    if (wood && squared <= hardSquared) grid.wood[index] = true;
                    grid.surfaceEdge[index] = Mathf.Min(grid.surfaceEdge[index],
                        BiomeRamp(hardMargin,softMargin,Mathf.Sqrt(squared)));
                }
            }
        }

        static float FootprintDistanceSquared(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            static float Cross(Vector2 first, Vector2 second) => first.x*second.y-first.y*second.x;
            static float Segment(Vector2 p, Vector2 start, Vector2 end)
            {
                var edge = end-start;
                return (p-start-edge*Mathf.Clamp01(Vector2.Dot(p-start,edge)/edge.sqrMagnitude)).sqrMagnitude;
            }

            // Upward facing triangles wind clockwise in XZ.
            if (Cross(b-a,p-a) <= 0 && Cross(c-b,p-b) <= 0 && Cross(a-c,p-c) <= 0) return 0;
            return Mathf.Min(Segment(p,a,b),Mathf.Min(Segment(p,b,c),Segment(p,c,a)));
        }

        Mesh BuildFullerMapleCanopyV44(Mesh source)
        {
            var mesh = BuildMapleCanopyVariantV45(source, 3, 20, 1.48f, out float fraction);
            UplandLeafCardFractionV441 = fraction;
            return mesh;
        }

        static Mesh BuildMapleCanopyVariantV45(Mesh source, int skipNumerator, int skipModulus, float cardScale, out float keptFraction)
        {
            var srcVerts = source.vertices;
            var srcNormals = source.normals;
            var srcTangents = source.tangents;
            var srcUv = source.uv;
            var srcColors = source.colors32;
            var indices = source.GetTriangles(0);
            int estTris = Mathf.CeilToInt(indices.Length * (1f - (float)skipNumerator / skipModulus));
            var kept = new List<int>(estTris);
            var remap = new int[srcVerts.Length];
            for (int i = 0; i < remap.Length; i++) remap[i] = -1;

            var bounds = source.bounds;
            Vector3 crownCore = bounds.center - Vector3.up * (bounds.extents.y * .18f);
            float puffPush = Mathf.Max(0f, cardScale - 1f) * .10f;
            var lobeSize = new Vector3(Mathf.Max(.01f, bounds.size.x / 3),
                Mathf.Max(.01f, bounds.size.y / 2), Mathf.Max(.01f, bounds.size.z / 3));
            var lobeCenters = new Vector3[18];
            var lobeCounts = new int[lobeCenters.Length];
            int CrownLobe(Vector3 position)
            {
                Vector3 relative = position - bounds.min;
                int x = Mathf.Clamp((int)(relative.x / lobeSize.x), 0, 2);
                int y = Mathf.Clamp((int)(relative.y / lobeSize.y), 0, 1);
                int z = Mathf.Clamp((int)(relative.z / lobeSize.z), 0, 2);
                return x + 3 * (z + 3 * y);
            }
            foreach (var position in srcVerts)
            {
                int lobe = CrownLobe(position);
                lobeCenters[lobe] += position;
                lobeCounts[lobe]++;
            }
            for (int lobe = 0; lobe < lobeCenters.Length; lobe++)
                if (lobeCounts[lobe] > 0) lobeCenters[lobe] /= lobeCounts[lobe];

            var outVerts = new List<Vector3>(estTris);
            var outNormals = srcNormals != null && srcNormals.Length == srcVerts.Length ? new List<Vector3>(estTris) : null;
            var outTangents = srcTangents != null && srcTangents.Length == srcVerts.Length ? new List<Vector4>(estTris) : null;
            var outUv = srcUv != null && srcUv.Length == srcVerts.Length ? new List<Vector2>(estTris) : null;
            var outColors = srcColors != null && srcColors.Length == srcVerts.Length ? new List<Color32>(estTris) : null;
            var corners = new int[6];

            for (int first = 0; first < indices.Length; first += 6)
            {
                int card = first/6;
                if (skipNumerator > 0 && (card*7)%skipModulus < skipNumerator) continue;
                int count = 0;
                var center = Vector3.zero;
                int end = Mathf.Min(first+6, indices.Length);
                for (int i = first; i < end; i++)
                {
                    int index = indices[i];
                    if (System.Array.IndexOf(corners, index, 0, count) >= 0) continue;
                    corners[count++] = index;
                    center += srcVerts[index];
                }
                center /= Mathf.Max(1, count);
                Vector3 radial = center - crownCore;
                Vector3 radialDir = radial.sqrMagnitude > 0.0001f ? radial.normalized : Vector3.up;
                int lobe = CrownLobe(center);
                Vector3 lobeCenter = lobeCenters[lobe] - Vector3.up * (lobeSize.y * .24f);
                Vector3 puffedCenter = center + (radialDir + Vector3.up * .35f) * puffPush;
                if (lobeCounts[lobe] >= 4)
                    puffedCenter = Vector3.Lerp(puffedCenter, lobeCenters[lobe], .08f);

                for (int i = first; i < end; i++)
                {
                    int oldIdx = indices[i];
                    int newIdx = remap[oldIdx];
                    if (newIdx < 0)
                    {
                        newIdx = outVerts.Count;
                        remap[oldIdx] = newIdx;
                        Vector3 pos = puffedCenter + (srcVerts[oldIdx] - center) * cardScale;
                        outVerts.Add(pos);
                        if (outNormals != null)
                        {
                            Vector3 domeN = pos - crownCore;
                            domeN = domeN.sqrMagnitude > 0.0001f ? domeN.normalized : Vector3.up;
                            Vector3 lobeN = pos - lobeCenter;
                            if (lobeCounts[lobe] >= 4 && lobeN.sqrMagnitude > .0001f)
                                domeN = Vector3.Slerp(domeN, lobeN.normalized, .33f);
                            Vector3 origN = srcNormals[oldIdx];
                            if (Vector3.Dot(origN, domeN) < 0f) origN = -origN;
                            outNormals.Add(Vector3.Slerp(origN, domeN, .86f).normalized);
                        }
                        outTangents?.Add(srcTangents[oldIdx]);
                        outUv?.Add(srcUv[oldIdx]);
                        outColors?.Add(srcColors[oldIdx]);
                    }
                    kept.Add(newIdx);
                }
            }

            var mesh = new Mesh
            {
                name = source.name + "_V45",
                indexFormat = outVerts.Count > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16
            };
            mesh.SetVertices(outVerts);
            if (outNormals != null) mesh.SetNormals(outNormals);
            if (outTangents != null) mesh.SetTangents(outTangents);
            if (outUv != null) mesh.SetUVs(0, outUv);
            if (outColors != null) mesh.SetColors(outColors);
            mesh.SetTriangles(kept, 0);
            mesh.RecalculateBounds();
            keptFraction = (float)kept.Count / indices.Length;
            return mesh;
        }
    }
}
