using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static Deepsea.SeaSeamlessWorldAndNauticalUIV29;

namespace Deepsea
{
    public sealed partial class SeaLifeRuntime
    {
        internal Light AtmosphereSunV37 => sun;

        internal void SetTideShellHeightV381(int index, float height)
        {
            var p = shellPositions[index];
            p.y = height;
            shellPositions[index] = p;
            shellObjects[index].position = p;
        }

        internal Vector3 TideShellPositionV381(int index) => shellPositions[index];
        internal int TideShellCountV381 => shellPositions.Count;
    }

    [DefaultExecutionOrder(1200)]
    public sealed partial class SeaCinematicLightingAndAtmosphereV37 : MonoBehaviour
    {
        internal static bool Enabled => true;
        internal static bool AtmospherePresentedV45 { get; private set; }

        const int MaximumContacts = 64;
        const int Grid = 5;
        const float DefaultFocusDistance = 21.5f;
        internal const float FocalLengthMm = 155f;
        const float MinimumAperture = 3.2f;
        internal const float MaximumSubjectCoC = .042f;
        static readonly int Coast = Shader.PropertyToID("_CoastAtmosphereV37");
        static readonly int Mist = Shader.PropertyToID("_CoastMistV37");
        static readonly int RayColor = Shader.PropertyToID("_RayColor");
        static readonly int ShaftWeight = Shader.PropertyToID("_ShaftWeight");
        static readonly int V40Presentation = Shader.PropertyToID("_CoastV40Presentation");
        static readonly int V40HullWorldToLocal = Shader.PropertyToID("_CoastV40HullWorldToLocal");
        static readonly int V40PlantTint = Shader.PropertyToID("_CoastV40PlantTint");

        static readonly Color[] MistColors = {
            new Color(.46f,.58f,.68f,.18f), new Color(.48f,.66f,.76f,.17f),
            new Color(.52f,.55f,.64f,.20f), new Color(.10f,.20f,.30f,.15f)
        };

        static readonly Vector3[] Origins = {
            new Vector3(-16.2f, 9.4f,  8.2f),
            new Vector3(-14.4f, 8.8f,  5.4f),
            new Vector3(-12.8f, 8.2f,  2.6f),
            new Vector3(-11.8f, 8.4f, -2.2f),
            new Vector3(-10.5f, 7.6f, -5.8f),
            new Vector3( -9.8f, 8.0f,  6.8f),
            new Vector3( -7.6f, 7.6f,  9.4f),
            new Vector3( -6.8f, 7.4f,  4.2f),
            new Vector3( -5.2f, 7.2f, 10.2f)
        };

        static readonly Vector3[] ShaftDimensions = {
            new Vector3(6.4f, 17f, .46f), new Vector3(5.6f, 15f, .38f), new Vector3(6.8f, 15f, .36f),
            new Vector3(5.8f, 16f, .38f), new Vector3(7.2f, 17f, .34f), new Vector3(5.6f, 15f, .36f),
            new Vector3(6.8f, 16f, .30f), new Vector3(6.0f, 14f, .28f), new Vector3(7.6f, 17f, .26f)
        };

        readonly List<Renderer> newCasters = new List<Renderer>();
        readonly List<MeshRenderer> hiddenClutter = new List<MeshRenderer>();
        readonly List<MeshRenderer> focusLandmarks = new List<MeshRenderer>();
        readonly Plane[] cameraFrustum = new Plane[6];
        SeaLifeRuntime game;
        SeaBayExpansionAndBuildSpaceV28 bay;
        SeaSeamlessWorldAndNauticalUIV29 coast;
        Light sun;
        Transform visual;
        Material beamMaterial;
        Mesh beamMesh, shadeMesh;
        Volume volume;
        VolumeProfile profile;
        DepthOfField dof;
        readonly Transform[] shafts = new Transform[Origins.Length];
        float priorShadowStrength, priorLodBias;
        AnisotropicFiltering priorAnisotropicFiltering;
        bool renderingBudgetActive;
        int priorVSyncCount, priorTargetFrameRate;
        UniversalRenderPipelineAsset optimizedPipeline;
        UniversalAdditionalCameraData budgetedCameraData;
        AntialiasingMode priorAntialiasing;
        ScriptableRendererFeature ssaoFeature;
        bool ssaoOriginalActive;
        Transform v45StaticBatches;
        Transform v45CoralV311Batches;
        Transform v45ShadowProxies;
        Transform v45ShelfTiles, v45WaterTiles, v45BoatShadowProxy;
        MeshRenderer shelfSourceRendererV45, waterSourceRendererV45;
        readonly List<MeshRenderer> shelfTileRenderersV45 = new List<MeshRenderer>();
        readonly List<MeshRenderer> waterTileRenderersV45 = new List<MeshRenderer>();
        bool lateWorldOptimizedV45, v311BatchesActiveV45, shelfTilesActiveV45, waterTilesActiveV45;
        readonly List<(MeshRenderer renderer, Material enhancedMat)> v311CoralRenderersV45 =
            new List<(MeshRenderer, Material)>();
        MeshRenderer deepFloorRendererV45;
        Material deepFloorOriginalMatV45, deepFloorOrderedMatV45;
        readonly List<(Bloom bloom, BloomDownscaleMode downscale, int maxIter)> bloomOverridesV45 =
            new List<(Bloom, BloomDownscaleMode, int)>();
        CoastMapleLeaves legacyFallingLeaves;
        bool legacyFallingLeavesWasVisible;
        readonly List<MeshRenderer> batchedSourceRenderers = new List<MeshRenderer>();
        readonly List<(MeshFilter filter, Mesh full, Mesh distant, Bounds bounds, bool reef)> canopyLodBindings =
            new List<(MeshFilter, Mesh, Mesh, Bounds, bool)>();
        readonly List<(MeshFilter filter, Mesh original)> canopyOriginalMeshesV45 =
            new List<(MeshFilter, Mesh)>();
        readonly List<(MeshFilter filter, Mesh full, Mesh distant, Bounds bounds)> distantCabinLodBindingsV45 =
            new List<(MeshFilter, Mesh, Mesh, Bounds)>();
        readonly List<(MeshRenderer renderer, Material original, Material summer)> summerCanopyBindings =
            new List<(MeshRenderer, Material, Material)>();
        readonly List<(Material mat, float originalCull)> cullOverrides =
            new List<(Material, float)>();
        readonly List<(object owner, FieldInfo field, object value)> pipelineOverrides =
            new List<(object, FieldInfo, object)>();
        readonly List<(MeshRenderer renderer, ShadowCastingMode mode)> distantCasters =
            new List<(MeshRenderer, ShadowCastingMode)>();
        Color daylightBeamColor;
        Mesh tidePoolMesh, originalTidePool, originalTidePoolCollision;
        MeshFilter tidePool;
        MeshCollider tidePoolCollider;
        Renderer tidePoolRenderer, shallowManta;
        Material originalTidePoolMaterial, tidePoolSandstone;
        Transform boatVisual, bowCraft, inlandScenery;
        bool shallowMantaWasEnabled, v40Presented;
        readonly List<Object> v40Assets = new List<Object>();
        readonly List<(Renderer renderer, Material[] original, Material[] refined)> rockBindings =
            new List<(Renderer, Material[], Material[])>();
        readonly List<(MeshFilter filter, Mesh original, Mesh smoothed)> ecoTerraceBindings =
            new List<(MeshFilter, Mesh, Mesh)>();
        Vector3 lighthouseCenterV444;
        float lighthouseRadiusV444;
        Vector3 tidePoolOriginalPosition, tidePoolOriginalScale;
        float[] originalShellHeight, refinedShellHeight;
        bool presented = true, previousInRoom;
        Vector3 focusCameraOffset, lastBoatTarget, lastShaftCameraPosition, lastShaftDirection;
        Quaternion focusCameraRotation;
        Matrix4x4 focusProjection;
        bool focusCurrent, shaftsCurrent;
        int shaftWatch = -1;

        internal int Contacts { get; private set; }
        internal int UplandMapleCount { get; private set; }
        internal int Shafts => shafts.Length;
        internal bool ExteriorEffects { get; private set; }
        internal bool FocusActive => dof.active;
        internal float FocusDistance => dof.focusDistance.value;
        internal float FocusAperture => dof.aperture.value;
        internal float SubjectNearDepth { get; private set; }
        internal float SubjectFarDepth { get; private set; }
        internal int VisibleLandmarkCount { get; private set; }
        internal float BeamOpacity => beamMaterial.GetColor(RayColor).a;

        internal static void Attach(SeaLifeRuntime runtime, SeaBayExpansionAndBuildSpaceV28 layout,
            SeaSeamlessWorldAndNauticalUIV29 scenery, Transform roots)
        {
            var effect = runtime.gameObject.AddComponent<SeaCinematicLightingAndAtmosphereV37>();
            effect.Initialize(runtime, layout, scenery, roots);
        }

        void Initialize(SeaLifeRuntime runtime, SeaBayExpansionAndBuildSpaceV28 layout,
            SeaSeamlessWorldAndNauticalUIV29 scenery, Transform roots)
        {
            game = runtime;
            bay = layout;
            coast = scenery;
            sun = game.AtmosphereSunV37;
            priorShadowStrength = sun.shadowStrength;
            visual = new GameObject("V37 Coast Atmosphere").transform;
            visual.SetParent(game.exterior, false);

            beamMaterial = new Material(Resources.Load<Material>("SeaAtmosphereV37/BeamKeep")) { enableInstancing = true };
            daylightBeamColor = beamMaterial.GetColor(RayColor);
            beamMesh = MakeBeam(1f);
            for (int i = 0; i < shafts.Length; i++)
            {
                var card = new GameObject("Sun shaft " + (i + 1));
                card.transform.SetParent(visual, false);
                card.transform.localScale = new Vector3(ShaftDimensions[i].x, ShaftDimensions[i].y, 1);
                var weightedMesh = MakeBeam(ShaftDimensions[i].z);
                v40Assets.Add(weightedMesh);
                AddRenderer(card, weightedMesh, beamMaterial);
                shafts[i] = card.transform;
            }
            CollectFocusLandmarks();
            BuildContactShade(roots);
            ConfigureVolume();

            FitCoastalFixturesV38();
            BuildDriftingLeavesV381();
            BuildBowCraftV40();
            CollectCoastalRockBindingsV40();
            CollectClutter();
            BuildInlandSceneryV40();
            CollectDistantCasters(game.world);
            CollectDistantCasters(roots);
            SetDistantCasterBudget(true);
            BatchStaticCoastAndReefV45(roots);
            AtmospherePresentedV45 = true;

            ApplyWatch(game.GameplayV34.State.watch);
            Debug.Log("SEA_ATMOSPHERE_V37_READY beams=" + Shafts + " contacts=" + Contacts + " distantShadowsOff=" + distantCasters.Count);
        }

        void BuildDriftingLeavesV381()
        {
            legacyFallingLeaves = FindObjectOfType<CoastMapleLeaves>();
            if (legacyFallingLeaves != null)
                legacyFallingLeavesWasVisible = legacyFallingLeaves.visible;

            var leafGo = new GameObject("V38_DriftingMapleLeaves");
            leafGo.transform.SetParent(visual, false);
            leafGo.transform.position = new Vector3(-26.8f, 5.4f, 6.6f);
            var mapleLeafParticles = leafGo.AddComponent<ParticleSystem>();
            var main = mapleLeafParticles.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(7f, 12f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.35f, 0.85f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.09f, 0.16f);
            main.startRotation3D = true;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.92f, 0.32f, 0.18f, 0.88f),
                new Color(0.98f, 0.58f, 0.22f, 0.92f)
            );
            main.maxParticles = 28;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = mapleLeafParticles.emission;
            emission.rateOverTime = 2.4f;

            var shape = mapleLeafParticles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(7.5f, 3.5f, 7.5f);

            var vel = mapleLeafParticles.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(0.45f, 0.95f);
            vel.y = new ParticleSystem.MinMaxCurve(-0.38f, -0.15f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.35f, 0.25f);

            var psRenderer = leafGo.GetComponent<ParticleSystemRenderer>();
            psRenderer.sharedMaterial = Resources.Load<Material>("CoastMaple/MapleLeaf");
            psRenderer.shadowCastingMode = ShadowCastingMode.Off;

            mapleLeafParticles.useAutoRandomSeed = false;
            mapleLeafParticles.randomSeed = 38;
            Debug.Log($"V381_LEAVES_READY maxParticles={main.maxParticles}");
        }

        void FitCoastalFixturesV38()
        {
            var harborHead = game.world.Find("V27_HarborAndReefArt/V27_PierHeadLanternAndCargo");
            int fixedPosts = 0;
            if (harborHead != null)
            {
                FitPierLanternFoot(harborHead.position);
                fixedPosts++;
            }

            var pool = game.exterior.Find("室外活动/栈桥旁潮池/潮池浅石");
            if (pool != null && pool.TryGetComponent(out tidePool))
            {
                originalTidePool = tidePool.sharedMesh;
                tidePoolCollider = pool.GetComponent<MeshCollider>();
                if (tidePoolCollider != null) originalTidePoolCollision = tidePoolCollider.sharedMesh;
                tidePoolOriginalPosition = pool.position;
                tidePoolOriginalScale = pool.localScale;
                tidePoolMesh = BuildFacetedStone("V40 Tide Pool Sandstone",true);
                tidePoolRenderer = pool.GetComponent<Renderer>();
                originalTidePoolMaterial = tidePoolRenderer != null ? tidePoolRenderer.sharedMaterial : null;
                var limestone = Resources.Load<Material>("CoastMaple/Limestone");
                if (limestone != null)
                {
                    tidePoolSandstone = new Material(limestone) { name = "V40 Warm Tidal Sandstone" };
                    tidePoolSandstone.SetColor("_BaseColor",new Color(.88f,.76f,.57f));
                    tidePoolSandstone.SetFloat("_NormalStrength",.16f);
                    v40Assets.Add(tidePoolSandstone);
                }
                SetTidePoolPresentation(true);
                Physics.SyncTransforms();
                originalShellHeight = new float[game.TideShellCountV381];
                refinedShellHeight = new float[originalShellHeight.Length];
                for (int i = 0; i < originalShellHeight.Length; i++)
                {
                    Vector3 shell = game.TideShellPositionV381(i);
                    originalShellHeight[i] = refinedShellHeight[i] = shell.y;
                    if (tidePoolCollider != null && tidePoolCollider.Raycast(new Ray(shell + Vector3.up * 2, Vector3.down), out var hit, 4))
                        refinedShellHeight[i] = hit.point.y + .04f;
                    game.SetTideShellHeightV381(i,refinedShellHeight[i]);
                }
            }
            Debug.Log($"V38_COAST_FIXTURES_READY pierFoot={fixedPosts} tidePool={(tidePoolMesh != null)}");
        }

        void SetTidePoolPresentation(bool refined)
        {
            if (tidePool == null) return;
            var pool = tidePool.transform;
            var position = tidePoolOriginalPosition;
            if (refined) position.y = SeaLifeRuntime.Sea - .16f;
            pool.position = position;
            pool.localScale = refined ? new Vector3(6.2f,.92f,4.2f) : tidePoolOriginalScale;
            tidePool.sharedMesh = refined ? tidePoolMesh : originalTidePool;
            if (tidePoolRenderer != null && tidePoolSandstone != null)
                tidePoolRenderer.sharedMaterial = refined ? tidePoolSandstone : originalTidePoolMaterial;
            if (tidePoolCollider != null)
                tidePoolCollider.sharedMesh = refined ? tidePoolMesh : originalTidePoolCollision;
            var heights = refined ? refinedShellHeight : originalShellHeight;
            if (heights != null)
                for (int i = 0; i < heights.Length; i++) game.SetTideShellHeightV381(i,heights[i]);
        }

        void FitPierLanternFoot(Vector3 anchor)
        {
            anchor.y = SeaLifeRuntime.Sea;
            var root = game.Group("V381_PierHeadLanternFoot",visual,Vector3.zero);
            root.position = anchor;
            BuildLanternPlinthV381(game,root,Resources.Load<Material>("CoastMaple/Limestone"),
                Resources.Load<Material>("CoastRefinement/Wood"));
            bay.CombineStaticParts(root.gameObject);
        }

        internal static void BuildLanternPlinthV381(SeaLifeRuntime runtime, Transform root, Material stone, Material timber)
        {
            var coast = runtime.GetComponent<SeaSeamlessWorldAndNauticalUIV29>();
            float bed = coast != null ? coast.HeightAt(root.position.x,root.position.z) : root.position.y - 1.3f;
            float bottom = Mathf.Min(-.3f,bed - root.position.y - .12f);
            var foundation = BuildFacetedStone("V40 Lantern Foundation",false);
            (root.GetComponent<BayOwnedGeometryV28>() ?? root.gameObject.AddComponent<BayOwnedGeometryV28>()).meshes.Add(foundation);
            float rockHeight = (.57f - bottom) / foundation.bounds.size.y;
            float center = bottom - foundation.bounds.min.y * rockHeight;
            AddFoundation(root,foundation,stone,new Vector3(0,center,0),new Vector3(2.6f,rockHeight,2.35f),24);
            AddFoundation(root,foundation,stone,new Vector3(.77f,-.31f,-.35f),new Vector3(1.22f,1.05f,1.08f),-35);
            AddFoundation(root,foundation,stone,new Vector3(-.72f,-.30f,.40f),new Vector3(1.16f,.98f,1.14f),51);
            var corners = new[] { new Vector3(-.72f,0,-.60f),new Vector3(.72f,0,-.60f),
                new Vector3(.72f,0,.60f),new Vector3(-.72f,0,.60f) };
            for (int i = 0; i < corners.Length; i++)
            {
                Vector3 corner = corners[i];
                AddPlinthPart(runtime,root,PrimitiveType.Cylinder,"Fender pile",corner + Vector3.up*.20f,
                    new Vector3(.24f,.65f,.24f),Quaternion.identity,timber);
                Vector3 next = corners[(i+1)%corners.Length];
                Vector3 span = next-corner;
                AddPlinthPart(runtime,root,PrimitiveType.Cube,"Mooring collar",(corner+next)*.5f+Vector3.up*.60f,
                    new Vector3(.14f,.15f,span.magnitude+.22f),Quaternion.LookRotation(span),timber);
            }
        }

        static void AddFoundation(Transform parent, Mesh mesh, Material material, Vector3 position, Vector3 scale, float yaw)
        {
            var part = new GameObject("Faceted foundation rock");
            part.transform.SetParent(parent,false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.transform.localRotation = Quaternion.Euler(0,yaw,0);
            AddRenderer(part,mesh,material);
        }

        static void AddPlinthPart(SeaLifeRuntime runtime, Transform root, PrimitiveType primitive, string partName,
            Vector3 position, Vector3 scale, Quaternion rotation, Material material)
        {
            var part = runtime.Primitive(partName,primitive,root,position,scale,material);
            part.localRotation = rotation;
            if (part.TryGetComponent<Collider>(out var collider)) collider.enabled = false;
        }

        void BuildBowCraftV40()
        {
            boatVisual = game.boat.Find("船身随波 · 视觉层") ?? game.boat;
            var shader = Shader.Find("Deepsea/CoastMapleSurface");
            if (shader == null) return;
            var brass = new Material(shader) { name = "V40 Weathered Brass" };
            brass.SetColor("_BaseColor",new Color(.66f,.46f,.23f));
            brass.SetFloat("_Mode",7);
            brass.SetFloat("_NormalStrength",0);
            brass.SetFloat("_Metallic",.74f);
            brass.SetFloat("_Roughness",.39f);
            v40Assets.Add(brass);
            bowCraft = game.Group("V40 Bow Cleat",boatVisual,Vector3.zero);
            AddPlinthPart(game,bowCraft,PrimitiveType.Cylinder,"Cleat mounting plate",
                new Vector3(0,.28f,1.47f),new Vector3(.20f,.025f,.16f),Quaternion.identity,brass);
            AddPlinthPart(game,bowCraft,PrimitiveType.Cylinder,"Cleat post",
                new Vector3(0,.35f,1.47f),new Vector3(.065f,.065f,.065f),Quaternion.identity,brass);
            AddPlinthPart(game,bowCraft,PrimitiveType.Capsule,"Cleat horns",
                new Vector3(0,.41f,1.47f),new Vector3(.043f,.105f,.043f),Quaternion.Euler(0,0,90),brass);
            bay.CombineStaticParts(bowCraft.gameObject);
            bowCraft.gameObject.SetActive(false);
        }

        void CollectCoastalRockBindingsV40()
        {
            var rockShader = Shader.Find("Deepsea/CoastMapleSurface");
            var copies = new Dictionary<Material,Material>();
            foreach (var renderer in game.world.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer.name == "V26_ShallowMantaRay")
                {
                    shallowManta = renderer;
                    shallowMantaWasEnabled = renderer.enabled;
                }
                string label = renderer.name;
                bool coastalRock = label.Contains("Land_Rock") || label.StartsWith("EN_MapleFoot",System.StringComparison.Ordinal) ||
                    label.StartsWith("EN_MapleHeadland",System.StringComparison.Ordinal) ||
                    label.StartsWith("EN_Foreground_Rock_",System.StringComparison.Ordinal) ||
                    label.StartsWith("EN_FineShore_LOD",System.StringComparison.Ordinal);
                if (rockShader == null || !coastalRock) continue;
                var original = renderer.sharedMaterials;
                var refined = (Material[])original.Clone();
                for (int i = 0; i < original.Length; i++)
                {
                    var source = original[i];
                    if (source == null) continue;
                    if (!copies.TryGetValue(source,out var rock))
                    {
                        rock = new Material(source) { name = source.name + " V40 rock", shader = rockShader };
                        if (source.HasProperty("_MainTex") && !source.HasProperty("_BaseMap"))
                            rock.SetTexture("_BaseMap",source.GetTexture("_MainTex"));
                        bool authoredUv = source.shader.name == "Deepsea/CoastFineStone" ||
                            source.HasProperty("_Mode") && source.GetFloat("_Mode") > 1.5f;
                        rock.SetFloat("_Mode",authoredUv ? 8f : 0f);
                        rock.SetFloat("_NormalStrength",Mathf.Min(rock.GetFloat("_NormalStrength"),.35f));
                        rock.SetFloat("_Cull",(float)CullMode.Back);
                        copies.Add(source,rock);
                        v40Assets.Add(rock);
                    }
                    refined[i] = rock;
                }
                rockBindings.Add((renderer,original,refined));
            }
            Debug.Log($"V40_COAST_ART_READY rockRenderers={rockBindings.Count} shallowManta={(shallowManta != null)}");
        }

        void RefreshV40Presentation(bool value)
        {
            if (v40Presented != value)
            {
                v40Presented = value;
                Shader.SetGlobalFloat(V40Presentation,value ? 1 : 0);
                if (bowCraft != null) bowCraft.gameObject.SetActive(value);
                if (inlandScenery != null) inlandScenery.gameObject.SetActive(value);
                if (shallowManta != null) shallowManta.enabled = !value && shallowMantaWasEnabled;
                if (legacyFallingLeaves != null) legacyFallingLeaves.visible = !value && legacyFallingLeavesWasVisible;
                foreach (var renderer in hiddenClutter)
                    if (renderer != null) renderer.enabled = !value;
                foreach (var rock in rockBindings)
                    if (rock.renderer != null) rock.renderer.sharedMaterials = value ? rock.refined : rock.original;
                foreach (var canopy in summerCanopyBindings)
                    if (canopy.renderer != null) canopy.renderer.sharedMaterial = value ? canopy.summer : canopy.original;
                foreach (var co in cullOverrides)
                    if (co.mat != null) co.mat.SetFloat("_Cull", value ? (float)CullMode.Back : co.originalCull);
                if (deepFloorRendererV45 != null && deepFloorOrderedMatV45 != null)
                    deepFloorRendererV45.sharedMaterial = value ? deepFloorOrderedMatV45 : deepFloorOriginalMatV45;
                SetPaintedShorePresentationV45(value);
                SetPaintedHillsidePresentationV45(value);
                SetEcoTerracePresentation(value);
            }
            if (value && boatVisual != null)
                Shader.SetGlobalMatrix(V40HullWorldToLocal,boatVisual.worldToLocalMatrix);
        }

        static bool IsLegacyPine(Transform node) =>
            node.name.StartsWith("V33_CoastalPine_",System.StringComparison.Ordinal);

        internal bool ClutterVisibilityMatches(bool visible)
        {
            if (hiddenClutter.Count == 0) return false;
            foreach (var renderer in hiddenClutter)
                if (renderer == null || renderer.enabled != visible) return false;
            return true;
        }

        void CollectClutter()
        {
            foreach (var renderer in game.exterior.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!renderer.enabled) continue;
                var material = renderer.sharedMaterial;
                var parent = renderer.transform.parent;
                if (material != null && parent != null &&
                    parent.name.StartsWith("V33_MeadowCell_",System.StringComparison.Ordinal) &&
                    (material.name == "V33_MeadowGrass" || material.name == "V33_WoodlandFern"))
                {
                    hiddenClutter.Add(renderer);
                    continue;
                }
                for (var node = renderer.transform; node != null && node != game.exterior; node = node.parent)
                {
                    Vector3 position = node.position;
                    bool beachReed = node.name.StartsWith("V31_ShoreReed_",System.StringComparison.Ordinal) &&
                        (position.y < SeaLifeRuntime.Sea+.75f ||
                         coast.CoastBiomeAt(position.x,position.z,position.y+.05f).x <= .42f);
                    if (!beachReed && !IsLegacyPine(node) &&
                        !node.name.StartsWith("V33_Meadow_0_",System.StringComparison.Ordinal) &&
                        !node.name.StartsWith("V33_Meadow_1_",System.StringComparison.Ordinal)) continue;
                    hiddenClutter.Add(renderer);
                    break;
                }
            }
        }

        void BuildInlandSceneryV40()
        {
            inlandScenery = game.Group("V40 Inland Scenery",game.exterior,Vector3.zero);
            var exclusions = new List<Bounds>();
            var meadowExclusions = new List<Bounds>();
            var houseFootings = new List<Bounds>();
            var trees = new List<Vector3>();
            var nativeBarkRoots = new List<(int treeIndex, Transform bark)>();
            var woodWalkways = new List<MeshFilter>();
            var stonePaths = new List<MeshFilter>();
            Transform mapleSource = null;
            Transform lighthouse = null;
            MeshRenderer towerFooting = null;
            foreach (var node in game.exterior.GetComponentsInChildren<Transform>())
            {
                if (node.name.StartsWith("V31_NPC_House_",System.StringComparison.Ordinal))
                {
                    var skirt = node.Find("GroundedSeaStoneSkirt");
                    Bounds footingBounds = skirt != null && skirt.TryGetComponent<MeshRenderer>(out var skirtRenderer) ?
                        skirtRenderer.bounds : new Bounds(node.position,new Vector3(6.8f,1,6.8f));
                    houseFootings.Add(new Bounds(footingBounds.center,new Vector3(footingBounds.size.x,200,footingBounds.size.z)));
                    exclusions.Add(new Bounds(footingBounds.center,new Vector3(footingBounds.size.x,200,footingBounds.size.z)));
                    meadowExclusions.Add(new Bounds(footingBounds.center,new Vector3(
                        Mathf.Max(3.8f, footingBounds.size.x + .15f), 200, Mathf.Max(3.8f, footingBounds.size.z + .15f))));
                    foreach (var subFilter in node.GetComponentsInChildren<MeshFilter>())
                        if (subFilter.sharedMesh != null && subFilter.sharedMesh.isReadable &&
                            (subFilter.name.Contains("Deck") || subFilter.name.StartsWith("Authored_Village_",System.StringComparison.Ordinal)))
                            woodWalkways.Add(subFilter);
                }
                else if (node.parent != null && node.parent.name == "V31_VillageStonePaths")
                {
                    exclusions.Add(new Bounds(node.position,new Vector3(1.45f,200,1.45f)));
                    if (node.name == "V31_MergedPath_V31_VillageFoundationStone" &&
                        node.TryGetComponent<MeshFilter>(out var path))
                        stonePaths.Add(path);
                }
                else if (node.name == "EN_Pier_Wood_04_LOD0" ||
                         (node.parent != null && node.parent.name == "V31_SupportedShoreAccess"))
                {
                    if (node.TryGetComponent<MeshFilter>(out var walkway)) woodWalkways.Add(walkway);
                }
                else if (node.name == "HeroLighthouse")
                    lighthouse = node;
                else if (node.name == "EN_V17_TowerFooting_FootingStone_04_LOD0")
                    towerFooting = node.GetComponent<MeshRenderer>();
                else if (node.name.StartsWith("V29_CoastMaple_",System.StringComparison.Ordinal))
                {
                    trees.Add(node.position);
                    if (mapleSource == null) mapleSource = node;
                }
                else if (node.name.StartsWith("EN_RedMaple",System.StringComparison.Ordinal) &&
                         node.name.EndsWith("_Bark_LOD0",System.StringComparison.Ordinal))
                {
                    nativeBarkRoots.Add((trees.Count,node));
                    trees.Add(node.TryGetComponent<MeshRenderer>(out var barkRenderer) ? barkRenderer.bounds.center : node.position);
                }
            }
            exclusions.Add(new Bounds(new Vector3(-9,0,2.8f),new Vector3(8.4f,200,6.4f)));
            var footing = towerFooting != null ? towerFooting.bounds :
                new Bounds(lighthouse != null ? lighthouse.position : new Vector3(-24.4f,3.8f,4f),
                           new Vector3(2.7f,1,2.7f));
            lighthouseCenterV444 = footing.center;
            lighthouseRadiusV444 = Mathf.Clamp(Mathf.Min(footing.extents.x,footing.extents.z)*.86f,1.18f,1.42f);

            PreparePaintedHillsideV45(houseFootings);
            BuildUplandGrove(mapleSource,exclusions:exclusions,trees:trees);
            // Keep the existing grove placement. Use measured roots for the grass mask.
            foreach (var (treeIndex,bark) in nativeBarkRoots)
                trees[treeIndex] = SampleBarkRootWorld(bark,trees[treeIndex]);
            BuildPaintedHillsideMapV45(trees);
            SmoothAuthoredEcoTerracesV444(houseFootings,footing.center);
            SetEcoTerracePresentation(true);
            try
            {
                BuildVelvetMeadowV44(meadowExclusions,trees,woodWalkways,stonePaths);
            }
            finally
            {
                SetEcoTerracePresentation(false);
            }

            var stone = Resources.Load<Material>("CoastMaple/Limestone");
            var wallParts = new List<CombineInstance>();
            var blocks = BuildFacetedStone("Terrace wall block",false);
            var starts = new[] { new Vector2(-21,10),new Vector2(-21,-4),new Vector2(-25,-23) };
            var directions = new[] { new Vector2(.22f,.98f),new Vector2(-.24f,-.97f),new Vector2(.34f,.94f) };
            int wallSections = 0;
            for (int wall = 0; wall < starts.Length; wall++)
            {
                var run = FindTerraceRun(starts[wall],directions[wall],exclusions);
                if (run.Count == 0) continue;
                float yaw = Mathf.Atan2(directions[wall].x,directions[wall].y)*Mathf.Rad2Deg;
                for (int i = 0; i < run.Count; i++)
                {
                    var position = run[i];
                    var rotation = Quaternion.Euler(0,yaw+(i%2==0 ? 5 : -5),0);
                    AddInlandPart(wallParts,blocks,position+Vector3.up*.13f,rotation,new Vector3(.72f,.68f,.91f));
                    AddInlandPart(wallParts,blocks,position+Vector3.up*(i%3==0 ? .47f : .39f),
                        Quaternion.Euler(0,yaw+180,0),new Vector3(.63f,.48f,.83f));
                }
                wallSections++;
            }
            if (stone != null) AddInlandBatch("V40_InlandTerraceStoneWalls",wallParts,stone);
            Destroy(blocks);
            inlandScenery.gameObject.SetActive(false);
            Debug.Log($"V40_INLAND_READY wallSections={wallSections} batches={inlandScenery.childCount}");
        }

        static Vector3 SampleBarkRootWorld(Transform bark, Vector3 fallback)
        {
            if (!bark.TryGetComponent<MeshFilter>(out var filter) ||
                filter.sharedMesh == null || !filter.sharedMesh.isReadable) return fallback;

            var vertices = filter.sharedMesh.vertices;
            var toWorld = bark.localToWorldMatrix;
            float minY = float.PositiveInfinity;
            for (int i = 0; i < vertices.Length; i++)
            {
                vertices[i] = toWorld.MultiplyPoint3x4(vertices[i]);
                minY = Mathf.Min(minY,vertices[i].y);
            }

            Vector3 sum = Vector3.zero;
            int count = 0;
            foreach (var point in vertices)
            {
                if (point.y > minY+.45f) continue;
                sum += point;
                count++;
            }
            return count == 0 ? fallback : sum/count;
        }

        static bool IsEcoSubstrate(string name) =>
            name.StartsWith("EN_MapleSubstrate",System.StringComparison.Ordinal);

        static bool IsEcoMound(string name) =>
            name.StartsWith("EN_MapleInland",System.StringComparison.Ordinal);

        void SetEcoTerracePresentation(bool smooth)
        {
            foreach (var terrace in ecoTerraceBindings)
                if (terrace.filter != null) terrace.filter.sharedMesh = smooth ? terrace.smoothed : terrace.original;
        }

        internal bool EcoTerracesMatch(bool smooth)
        {
            if (ecoTerraceBindings.Count == 0) return false;
            foreach (var terrace in ecoTerraceBindings)
                if (terrace.filter == null || terrace.filter.sharedMesh != (smooth ? terrace.smoothed : terrace.original))
                    return false;
            return true;
        }

        void SmoothAuthoredEcoTerracesV444(List<Bounds> houseFootings, Vector3 lighthouseFooting)
        {
            int changedVertices = 0;
            float largestDrop = 0;
            float largestMoundDrop = 0;
            foreach (var filter in game.world.GetComponentsInChildren<MeshFilter>())
            {
                bool substrate = IsEcoSubstrate(filter.name);
                if (!substrate && !IsEcoMound(filter.name)) continue;
                var original = filter.sharedMesh;
                if (original == null || !original.isReadable ||
                    !original.name.EndsWith("_V30_Eco",System.StringComparison.Ordinal) ||
                    !filter.TryGetComponent<MeshRenderer>(out var renderer) || !renderer.enabled) continue;

                var bounds = renderer.bounds;
                var vertices = original.vertices;
                var origNormals = original.normals;
                bool hasOrigNormals = origNormals != null && origNormals.Length == vertices.Length;
                var toWorld = filter.transform.localToWorldMatrix;
                var toLocal = filter.transform.worldToLocalMatrix;
                bool changed = false;
                for (int i = 0; i < vertices.Length; i++)
                {
                    Vector3 point = toWorld.MultiplyPoint3x4(vertices[i]);
                    float ground = coast.HeightAt(point.x,point.z);
                    if (substrate && point.x <= -39.92f && hasOrigNormals && origNormals[i].y < .35f)
                    {
                        float buried = Mathf.Min(point.y, ground - .28f);
                        if (point.y - buried > .001f)
                        {
                            point.y = buried;
                            vertices[i] = toLocal.MultiplyPoint3x4(point);
                            changed = true;
                        }
                        continue;
                    }
                    if (point.y <= ground+.015f) continue;

                    float houseDistance = float.PositiveInfinity;
                    foreach (var house in houseFootings)
                        houseDistance = Mathf.Min(houseDistance,house.SqrDistance(point));
                    float pin = 1-BiomeRamp(1.0f*1.0f,5.2f*5.2f,houseDistance);
                    pin = Mathf.Max(pin,1-BiomeRamp(2.4f*2.4f,4.2f*4.2f,
                        HorizontalDistanceSquared(point,lighthouseFooting)));
                    float target;
                    if (substrate)
                    {
                        // Only feather the exposed perimeter of the six adjoining strips.
                        float west = BiomeRamp(-40,-28.5f,point.x);
                        float south = BiomeRamp(-40,-31.5f,point.z);
                        float north = 1-BiomeRamp(35.5f,44,point.z);
                        float perimeter = Mathf.Min(point.x+40,Mathf.Min(point.z+40,44-point.z));
                        if (houseDistance > .20f*.20f)
                            pin *= BiomeRamp(.06f,2.4f,perimeter);
                        target = Mathf.Lerp(ground-.065f,point.y,west*south*north);
                    }
                    else
                    {
                        float edge = Mathf.Min(Mathf.Min(point.x-bounds.min.x,bounds.max.x-point.x),
                                               Mathf.Min(point.z-bounds.min.z,bounds.max.z-point.z));
                        // Preserve the mound interior. Blend only its outer skirt.
                        if (edge >= 2.25f) continue;
                        float fade = BiomeRamp(.08f,2.25f,edge);
                        target = Mathf.Lerp(ground-.02f,point.y,fade);
                    }
                    if (pin >= .999f) continue;
                    float height = Mathf.Lerp(target,point.y,pin);
                    float drop = point.y-height;
                    if (drop <= .001f) continue;
                    point.y = height;
                    vertices[i] = toLocal.MultiplyPoint3x4(point);
                    changed = true;
                    changedVertices++;
                    largestDrop = Mathf.Max(largestDrop,drop);
                    if (!substrate) largestMoundDrop = Mathf.Max(largestMoundDrop,drop);
                }

                if (paintedHillsideV45 && hasOrigNormals)
                    for (int i = 0; i < vertices.Length; i++)
                    {
                        Vector3 point = toWorld.MultiplyPoint3x4(vertices[i]);
                        if (point.y < coast.HeightAt(point.x,point.z) + .02f) continue;
                        float lift = HillsideVisualLiftV45(point, origNormals[i].y);
                        if (lift < .002f) continue;
                        point.y += lift;
                        vertices[i] = toLocal.MultiplyPoint3x4(point);
                        changed = true;
                    }
                if (!changed) continue;
                var smoothed = Instantiate(original);
                smoothed.name = original.name;
                smoothed.vertices = vertices;
                smoothed.RecalculateNormals();
                if (substrate && hasOrigNormals)
                {
                    var recNorms = smoothed.normals;
                    for (int i = 0; i < recNorms.Length; i++)
                    {
                        if (origNormals[i].y > .45f && recNorms[i].y < .68f)
                            recNorms[i] = Vector3.Slerp(recNorms[i], Vector3.up, .72f).normalized;
                    }
                    smoothed.normals = recNorms;
                }
                smoothed.RecalculateBounds();
                ecoTerraceBindings.Add((filter,original,smoothed));
                v40Assets.Add(smoothed);
            }
            Debug.Log($"V444_ECO_TERRACES meshes={ecoTerraceBindings.Count} vertices={changedVertices} " +
                      $"protectedHouses={houseFootings.Count} maxDrop={largestDrop:F3} moundDrop={largestMoundDrop:F3}");
        }

        List<Vector3> FindTerraceRun(Vector2 start, Vector2 direction, List<Bounds> exclusions)
        {
            const int blockCount = 9;
            var best = new List<Vector3>(blockCount);
            var run = new List<Vector3>(blockCount);
            for (int zShift = -3; zShift <= 3; zShift++)
            for (int xShift = 0; xShift <= 20; xShift++)
            {
                float shift = ((xShift+1)/2)*(xShift%2==0 ? -1.25f : 1.25f);
                var anchor = start + new Vector2(shift,zShift);
                run.Clear();
                for (int i = 0; i < blockCount; i++)
                {
                    var point = anchor+direction*(i*.76f);
                    if (!TryInlandPlacement(point.x,point.y,exclusions,out var position))
                    {
                        run.Clear();
                        continue;
                    }
                    if (run.Count>0 && Mathf.Abs(run[run.Count-1].y-position.y)>.33f)
                        run.Clear();
                    run.Add(position);
                    if (run.Count>best.Count)
                    {
                        best.Clear();
                        best.AddRange(run);
                        if (best.Count==blockCount) return best;
                    }
                }
            }
            return best;
        }

        bool TryInlandPlacement(float x, float z, List<Bounds> exclusions, out Vector3 position)
        {
            float y = coast.HeightAt(x,z);
            position = new Vector3(x,y-.035f,z);
            if (y < SeaLifeRuntime.Sea+.85f || y > SeaLifeRuntime.Sea+9.5f) return false;
            foreach (var bounds in exclusions)
                if (bounds.Contains(position)) return false;
            return Mathf.Abs(coast.HeightAt(x+.25f,z)-coast.HeightAt(x-.25f,z)) < .49f &&
                Mathf.Abs(coast.HeightAt(x,z+.25f)-coast.HeightAt(x,z-.25f)) < .49f;
        }

        void AddInlandPart(List<CombineInstance> batch, Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale)
        {
            batch.Add(new CombineInstance { mesh=mesh, transform=inlandScenery.worldToLocalMatrix*Matrix4x4.TRS(position,rotation,scale) });
        }

        GameObject AddInlandBatch(string name, List<CombineInstance> parts, Material material)
        {
            if (parts.Count == 0) return null;
            var combined = new Mesh { name=name, indexFormat=IndexFormat.UInt32 };
            combined.CombineMeshes(parts.ToArray(),true,true);
            var bounds = combined.bounds;
            bounds.Expand(.24f);
            combined.bounds = bounds;
            var owner = game.Group(name,inlandScenery,Vector3.zero);
            AddRenderer(owner.gameObject,combined,material);
            v40Assets.Add(combined);
            return owner.gameObject;
        }

        void RegisterCanopyBatchLodV45(string name, List<CombineInstance> fullParts, List<CombineInstance> distantParts, Material material)
        {
            var go = AddInlandBatch(name, fullParts, material);
            if (go == null || distantParts.Count == 0) return;
            var distant = new Mesh { name = name + " Distant", indexFormat = IndexFormat.UInt32 };
            distant.CombineMeshes(distantParts.ToArray(), true, true);
            var bounds = distant.bounds;
            bounds.Expand(.24f);
            distant.bounds = bounds;
            v40Assets.Add(distant);
            var filter = go.GetComponent<MeshFilter>();
            var renderer = go.GetComponent<MeshRenderer>();
            canopyLodBindings.Add((filter, filter.sharedMesh, distant, renderer.bounds, false));
        }

        void BuildUplandGrove(Transform source, List<Vector3> trees, List<Bounds> exclusions)
        {
            if (source == null) return;
            var bark = source.Find("Bark");
            var leaves = source.Find("Leaves");
            if (bark == null || leaves == null) return;
            var barkMesh = bark.GetComponent<MeshFilter>().sharedMesh;
            var leafSource = leaves.GetComponent<MeshFilter>().sharedMesh;
            var barkMaterial = bark.GetComponent<MeshRenderer>().sharedMaterial;
            var leafMaterial = leaves.GetComponent<MeshRenderer>().sharedMaterial;
            if (barkMesh == null || leafSource == null || barkMaterial == null || leafMaterial == null) return;

            var leafMesh = BuildFullerMapleCanopyV44(leafSource);
            var lushCoastFullMesh = BuildMapleCanopyVariantV45(leafSource, 0, 20, 1.42f, out _);
            var distantLeafMesh = BuildMapleCanopyVariantV45(leafSource, 16, 20, 1.74f, out _);
            var distantBarkMesh = barkMesh.isReadable ? BuildClusteredLodMeshV45(barkMesh, 0.16f) : barkMesh;
            v40Assets.Add(leafMesh);
            v40Assets.Add(lushCoastFullMesh);
            v40Assets.Add(distantLeafMesh);
            if (distantBarkMesh != barkMesh) v40Assets.Add(distantBarkMesh);

            var coastMapleRenderers = new List<MeshRenderer>();
            var shoreMapleRenderers = new List<MeshRenderer>();
            var leftHouses = new List<Vector3>();
            foreach (var node in game.exterior.GetComponentsInChildren<Transform>())
            {
                if (node.name.StartsWith("V31_NPC_House_", System.StringComparison.Ordinal) && node.position.z < 12f)
                    leftHouses.Add(node.position);
            }
            leftHouses.Sort((a, b) => a.z.CompareTo(b.z));
            Vector3 courtyardAnchor = leftHouses.Count >= 2
                ? Vector3.Lerp(leftHouses[0], leftHouses[1], 0.60f)
                : new Vector3(-43.9f, 4.5f, -13.7f);
            Vector3 lighthouseHeroAnchor = lighthouseCenterV444 + new Vector3(-4.2f, 0f, 3.0f);

            // Also register sculpted Ghibli spherical-normal full & distance leaf-card LODs on V29_CoastMaple and EN_RedMaple
            if (leafSource.isReadable)
            {
                var fullVariantCache = new Dictionary<Mesh, Mesh>();
                var farVariantCache = new Dictionary<Mesh, Mesh>();
                foreach (var mf in game.exterior.GetComponentsInChildren<MeshFilter>())
                {
                    if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable ||
                        !mf.TryGetComponent<MeshRenderer>(out var mr) || !mr.enabled) continue;
                    string pn = mf.transform.parent != null ? mf.transform.parent.name : "";
                    bool coastTree = mf.name == "Leaves" && pn.StartsWith("V29_CoastMaple_", System.StringComparison.Ordinal);
                    bool shoreHero = mf.name.StartsWith("EN_RedMaple", System.StringComparison.Ordinal) &&
                                     mf.name.EndsWith("_Leaves_LOD0", System.StringComparison.Ordinal);
                    if (!coastTree && !shoreHero) continue;
                    if (coastTree) coastMapleRenderers.Add(mr);
                    else shoreMapleRenderers.Add(mr);

                    Mesh origMesh = mf.sharedMesh;
                    canopyOriginalMeshesV45.Add((mf, origMesh));
                    Mesh fullVariant;
                    if (origMesh == leafSource)
                    {
                        fullVariant = lushCoastFullMesh;
                    }
                    else if (!fullVariantCache.TryGetValue(origMesh, out fullVariant))
                    {
                        fullVariant = BuildMapleCanopyVariantV45(origMesh, 0, 20, 1.40f, out _);
                        fullVariantCache[origMesh] = fullVariant;
                        v40Assets.Add(fullVariant);
                    }
                    Mesh farVariant;
                    if (origMesh == leafSource)
                    {
                        farVariant = distantLeafMesh;
                    }
                    else if (!farVariantCache.TryGetValue(origMesh, out farVariant))
                    {
                        farVariant = BuildMapleCanopyVariantV45(origMesh, 13, 20, 1.56f, out _);
                        farVariantCache[origMesh] = farVariant;
                        v40Assets.Add(farVariant);
                    }
                    canopyLodBindings.Add((mf, fullVariant, farVariant, mr.bounds, false));
                }
            }

            var random = new System.Random(43029);
            const int tileCount = 4;
            var barkParts = new List<CombineInstance>[tileCount];
            var barkDistantParts = new List<CombineInstance>[tileCount];
            var leafParts = new List<CombineInstance>[tileCount];
            var leafDistantParts = new List<CombineInstance>[tileCount];
            for (int tile = 0; tile < tileCount; tile++)
            {
                barkParts[tile] = new List<CombineInstance>();
                barkDistantParts[tile] = new List<CombineInstance>();
                leafParts[tile] = new List<CombineInstance>();
                leafDistantParts[tile] = new List<CombineInstance>();
            }
            var heroLeafParts = new List<CombineInstance>();
            var heroLeafDistantParts = new List<CombineInstance>();
            var uplandPlacements = new List<(Vector3 pos, Quaternion rot, float scale, int tile)>(16);
            var shadowVertices = new List<Vector3>();
            var shadowUv = new List<Vector2>();
            var shadowIndices = new List<int>();
            var shadowColors = new List<Color32>();
            const float minimumGap = 3.8f;
            const int target = 16;
            for (int attempt = 0; attempt < 300 && UplandMapleCount < target; attempt++)
            {
                float x = Mathf.Lerp(-44,-19,(float)random.NextDouble());
                float z = Mathf.Lerp(-32,35,(float)random.NextDouble());
                float y = coast.GrassHeightAt(x,z);
                var position = new Vector3(x,y-.12f,z);
                if (coast.CoastBiomeAt(x,z,y).y < .34f || GrassNormal(x,z).y < .78f ||
                    exclusions.Exists(bounds => bounds.Contains(position))) continue;
                if (trees.Exists(tree => HorizontalDistanceSquared(tree,position) < minimumGap*minimumGap)) continue;

                float yaw = UplandMapleCount*137.5f;
                float scale = Mathf.Lerp(.80f,1.09f,(float)random.NextDouble());
                int tile = Mathf.Clamp(Mathf.FloorToInt((z+32)/17),0,tileCount-1);
                var rotation = Quaternion.Euler(0,yaw,0);
                AddInlandPart(barkParts[tile],barkMesh,position,rotation,Vector3.one*scale);
                AddInlandPart(barkDistantParts[tile],distantBarkMesh,position,rotation,Vector3.one*scale);
                uplandPlacements.Add((position, rotation, scale, tile));
                trees.Add(position);
                AddGroundPatch(position,2.5f*scale,shadowVertices,shadowUv,shadowIndices,shadowColors,true);
                UplandMapleCount++;
            }

            var outerPlacements = CollectOuterMaplesV442(trees, exclusions, barkMesh, distantBarkMesh, barkMaterial,
                shadowVertices, shadowUv, shadowIndices, shadowColors);

            // Option C: Pure Miyazaki Summer Broadleaf Island + ONLY 2 Iconic Hero Red Maple Landmarks
            // 1) Grand Lighthouse Hero Red Maple behind HeroLighthouse, 2) Single Cozy Courtyard Red Maple between left cabins
            bool IsLighthouseHeroCrown(Vector3 p) =>
                p.x < lighthouseCenterV444.x + 0.45f &&
                HorizontalDistanceSquared(p, lighthouseHeroAnchor) <= 6.3f * 6.3f;

            // Find the single closest tree to courtyardAnchor across all tree groups
            int courtyardWinnerGroup = -1; // 0=coast, 1=shore, 2=upland, 3=outer
            int courtyardWinnerIndex = -1;
            float bestCourtyardDistSq = 11f * 11f;
            for (int i = 0; i < coastMapleRenderers.Count; i++)
            {
                float d = HorizontalDistanceSquared(coastMapleRenderers[i].bounds.center, courtyardAnchor);
                if (d < bestCourtyardDistSq) { bestCourtyardDistSq = d; courtyardWinnerGroup = 0; courtyardWinnerIndex = i; }
            }
            for (int i = 0; i < shoreMapleRenderers.Count; i++)
            {
                float d = HorizontalDistanceSquared(shoreMapleRenderers[i].bounds.center, courtyardAnchor);
                if (d < bestCourtyardDistSq) { bestCourtyardDistSq = d; courtyardWinnerGroup = 1; courtyardWinnerIndex = i; }
            }
            for (int i = 0; i < uplandPlacements.Count; i++)
            {
                float d = HorizontalDistanceSquared(uplandPlacements[i].pos, courtyardAnchor);
                if (d < bestCourtyardDistSq) { bestCourtyardDistSq = d; courtyardWinnerGroup = 2; courtyardWinnerIndex = i; }
            }
            for (int i = 0; i < outerPlacements.Count; i++)
            {
                float d = HorizontalDistanceSquared(outerPlacements[i].pos, courtyardAnchor);
                if (d < bestCourtyardDistSq) { bestCourtyardDistSq = d; courtyardWinnerGroup = 3; courtyardWinnerIndex = i; }
            }

            var paintedUpland = BuildPaintedShoreSampleV45(lighthouseHeroAnchor, IsLighthouseHeroCrown,
                coastMapleRenderers, shoreMapleRenderers, uplandPlacements, leafSource,
                courtyardWinnerGroup, courtyardWinnerIndex);

            var summerTones = new[]
            {
                new Color(0.24f, 0.50f, 0.16f, 1f),
                new Color(0.29f, 0.55f, 0.18f, 1f),
                new Color(0.20f, 0.45f, 0.16f, 1f),
                new Color(0.33f, 0.58f, 0.19f, 1f)
            };
            var heroRedTone = new Color(0.85f, 0.235f, 0.15f, 1f);
            static void TuneFoliageMaterialV45(Material m, Color col)
            {
                m.SetColor("_BaseColor", col);
                if (m.HasProperty("_Cutoff")) m.SetFloat("_Cutoff", 0.30f);
            }

            var summerUplandMats = new Material[4];
            for (int i = 0; i < 4; i++)
            {
                summerUplandMats[i] = new Material(leafMaterial) { name = "V45_SummerGrove_" + i, enableInstancing = true };
                TuneFoliageMaterialV45(summerUplandMats[i], summerTones[i]);
                v40Assets.Add(summerUplandMats[i]);
            }
            var heroUplandMat = new Material(leafMaterial) { name = "V45_HeroRedGrove", enableInstancing = true };
            TuneFoliageMaterialV45(heroUplandMat, heroRedTone);
            v40Assets.Add(heroUplandMat);

            for (int i = 0; i < uplandPlacements.Count; i++)
            {
                if (paintedUpland.Contains(i)) continue;
                var u = uplandPlacements[i];
                bool isHero = IsLighthouseHeroCrown(u.pos) || (courtyardWinnerGroup == 2 && courtyardWinnerIndex == i);
                if (isHero)
                {
                    AddInlandPart(heroLeafParts, leafMesh, u.pos, u.rot, Vector3.one * u.scale);
                    AddInlandPart(heroLeafDistantParts, distantLeafMesh, u.pos, u.rot, Vector3.one * u.scale);
                }
                else
                {
                    AddInlandPart(leafParts[u.tile], leafMesh, u.pos, u.rot, Vector3.one * u.scale);
                    AddInlandPart(leafDistantParts[u.tile], distantLeafMesh, u.pos, u.rot, Vector3.one * u.scale);
                }
            }

            var outerLeafParts = new List<CombineInstance>[4];
            var outerLeafDistantParts = new List<CombineInstance>[4];
            for (int q = 0; q < 4; q++)
            {
                outerLeafParts[q] = new List<CombineInstance>(4);
                outerLeafDistantParts[q] = new List<CombineInstance>(4);
            }
            for (int i = 0; i < outerPlacements.Count; i++)
            {
                var o = outerPlacements[i];
                bool isHero = (courtyardWinnerGroup == 3 && courtyardWinnerIndex == i);
                if (isHero)
                {
                    AddInlandPart(heroLeafParts, leafMesh, o.pos, o.rot, Vector3.one * o.scale);
                    AddInlandPart(heroLeafDistantParts, distantLeafMesh, o.pos, o.rot, Vector3.one * o.scale);
                }
                else
                {
                    AddInlandPart(outerLeafParts[o.quad], leafMesh, o.pos, o.rot, Vector3.one * o.scale);
                    AddInlandPart(outerLeafDistantParts[o.quad], distantLeafMesh, o.pos, o.rot, Vector3.one * o.scale);
                }
            }

            for (int tile = 0; tile < tileCount; tile++)
            {
                RegisterCanopyBatchLodV45("V43 Upland Maple Bark "+tile,barkParts[tile],barkDistantParts[tile],barkMaterial);
                RegisterCanopyBatchLodV45("V43 Upland Maple Leaves "+tile,leafParts[tile],leafDistantParts[tile],summerUplandMats[tile]);
            }
            for (int q = 0; q < 4; q++)
                RegisterCanopyBatchLodV45("V44 Outer Maple Leaves "+q,outerLeafParts[q],outerLeafDistantParts[q],summerUplandMats[q]);
            if (heroLeafParts.Count > 0)
                RegisterCanopyBatchLodV45("V45 Hero Landmark Maple Leaves", heroLeafParts, heroLeafDistantParts, heroUplandMat);

            // Bind V29_CoastMaple_0..17 while strictly preserving exactly 4 distinct sharedMaterials (LushReviewV33 invariant)
            if (coastMapleRenderers.Count > 0)
            {
                var coastHeroFlags = new bool[coastMapleRenderers.Count];
                int coastHeroCount = 0;
                for (int i = 0; i < coastMapleRenderers.Count; i++)
                {
                    bool h = IsLighthouseHeroCrown(coastMapleRenderers[i].bounds.center) ||
                             (courtyardWinnerGroup == 0 && courtyardWinnerIndex == i);
                    coastHeroFlags[i] = h;
                    if (h) coastHeroCount++;
                }
                int greenSlotCount = coastHeroCount > 0 ? 3 : 4;
                var coastBase = coastMapleRenderers[0].sharedMaterial;
                var summerCoastMats = new Material[greenSlotCount];
                for (int i = 0; i < greenSlotCount; i++)
                {
                    summerCoastMats[i] = new Material(coastBase) { name = "V45_CoastSummer_" + i, enableInstancing = true };
                    TuneFoliageMaterialV45(summerCoastMats[i], summerTones[i]);
                    v40Assets.Add(summerCoastMats[i]);
                }
                Material heroCoastMat = null;
                if (coastHeroCount > 0)
                {
                    heroCoastMat = new Material(coastBase) { name = "V45_CoastHeroRed", enableInstancing = true };
                    TuneFoliageMaterialV45(heroCoastMat, heroRedTone);
                    v40Assets.Add(heroCoastMat);
                }
                int greenSeq = 0;
                for (int i = 0; i < coastMapleRenderers.Count; i++)
                {
                    var mr = coastMapleRenderers[i];
                    var targetMat = coastHeroFlags[i] ? heroCoastMat : summerCoastMats[(greenSeq++) % greenSlotCount];
                    summerCanopyBindings.Add((mr, mr.sharedMaterial, targetMat));
                }
            }

            // Bind EN_RedMaple_*_Leaves_LOD0 (shore hero trees)
            if (shoreMapleRenderers.Count > 0)
            {
                var shoreBase = shoreMapleRenderers[0].sharedMaterial;
                var summerShoreMats = new Material[4];
                for (int i = 0; i < 4; i++)
                {
                    summerShoreMats[i] = new Material(shoreBase) { name = "V45_ShoreSummer_" + i, enableInstancing = true };
                    TuneFoliageMaterialV45(summerShoreMats[i], summerTones[i]);
                    v40Assets.Add(summerShoreMats[i]);
                }
                var heroShoreMat = new Material(shoreBase) { name = "V45_ShoreHeroRed", enableInstancing = true };
                TuneFoliageMaterialV45(heroShoreMat, heroRedTone);
                v40Assets.Add(heroShoreMat);
                for (int i = 0; i < shoreMapleRenderers.Count; i++)
                {
                    var mr = shoreMapleRenderers[i];
                    bool isHero = IsLighthouseHeroCrown(mr.bounds.center) ||
                                  (courtyardWinnerGroup == 1 && courtyardWinnerIndex == i);
                    summerCanopyBindings.Add((mr, mr.sharedMaterial, isHero ? heroShoreMat : summerShoreMats[i % 4]));
                }
            }

            var contact = Resources.Load<Material>("SeaAtmosphereV37/ContactKeep");
            if (contact != null && shadowVertices.Count > 0)
            {
                var shadows = new Mesh { name = "V43 Grove Contacts" };
                shadows.SetVertices(shadowVertices);
                shadows.SetUVs(0,shadowUv);
                shadows.SetColors(shadowColors);
                shadows.SetTriangles(shadowIndices,0);
                var owner = game.Group("V43 Grove Contact Shadows",inlandScenery,Vector3.zero);
                AddRenderer(owner.gameObject,shadows,contact);
                v40Assets.Add(shadows);
            }
        }

        List<(Vector3 pos, Quaternion rot, float scale, int quad)> CollectOuterMaplesV442(List<Vector3> trees, List<Bounds> exclusions,
            Mesh bark, Mesh distantBark, Material barkMaterial,
            List<Vector3> shadowVertices, List<Vector2> shadowUv, List<int> shadowIndices, List<Color32> shadowColors)
        {
            var points = new[]
            {
                new Vector2(-28,38), new Vector2(-36.5f,46), new Vector2(-22,52),
                new Vector2(-48,26), new Vector2(-54,8), new Vector2(-52,-12),
                new Vector2(-46,-32), new Vector2(-34,-38), new Vector2(-58,36), new Vector2(-60,-24)
            };
            var barkParts = new List<CombineInstance>[4];
            var barkDistantParts = new List<CombineInstance>[4];
            for (int q = 0; q < 4; q++)
            {
                barkParts[q] = new List<CombineInstance>(4);
                barkDistantParts[q] = new List<CombineInstance>(4);
            }
            var placements = new List<(Vector3 pos, Quaternion rot, float scale, int quad)>(points.Length);
            for (int i = 0; i < points.Length; i++)
            {
                for (int attempt = 0; attempt < 65; attempt++)
                {
                    float angle = (attempt+i)*2.399963f;
                    float radius = Mathf.Sqrt(attempt)*1.45f;
                    var candidate = points[i]+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius;
                    float x = candidate.x, z = candidate.y;
                    float height = coast.GrassHeightAt(x,z);
                    var root = new Vector3(x,height-.13f,z);
                    if (coast.CoastBiomeAt(x,z,height).y < .37f || GrassNormal(x,z).y < .80f ||
                        exclusions.Exists(box => box.Contains(root)) ||
                        trees.Exists(tree => HorizontalDistanceSquared(tree,root) < 36f)) continue;

                    float scale = .87f+.05f*((i*7)%6);
                    var rotation = Quaternion.Euler(0,i*137.5f,0);
                    int quad = (x >= -44f ? 1 : 0) + (z >= 6f ? 2 : 0);
                    AddInlandPart(barkParts[quad],bark,root,rotation,Vector3.one*scale);
                    AddInlandPart(barkDistantParts[quad],distantBark,root,rotation,Vector3.one*scale);
                    placements.Add((root, rotation, scale, quad));
                    trees.Add(root);
                    AddGroundPatch(root,2.5f*scale,shadowVertices,shadowUv,shadowIndices,shadowColors,true);
                    OuterMapleCountV442++;
                    break;
                }
            }
            for (int q = 0; q < 4; q++)
                RegisterCanopyBatchLodV45("V44 Outer Maple Bark "+q,barkParts[q],barkDistantParts[q],barkMaterial);
            return placements;
        }

        static float HorizontalDistanceSquared(Vector3 first,Vector3 second)
        {
            float x = first.x-second.x;
            float z = first.z-second.z;
            return x*x+z*z;
        }

        Vector3 GrassNormal(float x,float z)
        {
            float xRise = coast.GrassHeightAt(x+.35f,z)-coast.GrassHeightAt(x-.35f,z);
            float zRise = coast.GrassHeightAt(x,z+.35f)-coast.GrassHeightAt(x,z-.35f);
            return new Vector3(-xRise,.70f,-zRise).normalized;
        }

        static Mesh BuildFacetedStone(string name, bool shelf)
        {
            const int sides = 12;
            var heights = shelf ? new[]{-.44f,-.29f,.10f,.205f,.235f} : new[]{-.48f,-.31f,.18f,.37f,.45f};
            var radii = shelf ? new[]{.40f,.53f,.53f,.46f,.34f} : new[]{.34f,.51f,.50f,.38f,.23f};
            var rings = new Vector3[heights.Length,sides];
            for (int ring = 0; ring < heights.Length; ring++)
            for (int side = 0; side < sides; side++)
            {
                float angle = side*Mathf.PI*2/sides+(ring%2)*.12f;
                float radius = radii[ring]*(1+.10f*Mathf.Sin(side*2.03f+.63f));
                float y = heights[ring]+.021f*Mathf.Sin(side*1.74f+ring*.66f);
                rings[ring,side] = new Vector3(Mathf.Cos(angle)*radius,y,Mathf.Sin(angle)*radius);
            }
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            void Face(Vector3 a, Vector3 b, Vector3 c)
            {
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                uv.Add(new Vector2(a.x+.5f,a.z+.5f)); uv.Add(new Vector2(b.x+.5f,b.z+.5f)); uv.Add(new Vector2(c.x+.5f,c.z+.5f));
            }
            for (int side = 0; side < sides; side++)
            {
                int next = (side+1)%sides;
                for (int ring = 1; ring < heights.Length; ring++)
                {
                    Face(rings[ring-1,side],rings[ring,side],rings[ring,next]);
                    Face(rings[ring-1,side],rings[ring,next],rings[ring-1,next]);
                }
                int top = heights.Length-1;
                Face(new Vector3(0,heights[0],0),rings[0,side],rings[0,next]);
                Face(new Vector3(0,heights[top],0),rings[top,next],rings[top,side]);
            }
            var indices = new int[vertices.Count];
            for (int i = 0; i < indices.Length; i++) indices[i]=i;
            var mesh = new Mesh { name=name };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0,uv);
            mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            return mesh;
        }

        internal void ApplyWatch(int watch)
        {
            if (!presented || game.InRoom) return;
            if (watch == 3)
            {
                sun.shadowStrength = priorShadowStrength;
                return;
            }
            float pitch = watch == 1 ? 31f : watch == 0 ? 24f : 16f;
            float yaw = watch == 2 ? 34f : -44f;
            sun.transform.rotation = Quaternion.Euler(pitch, yaw, 0);
            sun.color = watch == 2 ? new Color(1, .68f, .42f) : new Color(1, .93f, .79f);
            sun.intensity = watch == 1 ? 2.05f : watch == 0 ? 1.62f : 1.22f;
            sun.shadowStrength = .75f;
            var sky = new Color(.28f, .42f, .56f);
            var bounce = new Color(.25f, .22f, .18f);
            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = new Color(.26f, .38f, .48f);
            RenderSettings.ambientGroundColor = bounce;
            var probe = new SphericalHarmonicsL2();
            probe.AddAmbientLight(new Color(.22f, .28f, .34f));
            probe.AddDirectionalLight(Vector3.up, sky, .32f);
            probe.AddDirectionalLight(Vector3.down, bounce, .22f);
            RenderSettings.ambientProbe = probe;
        }

        internal void PresentForReview(bool value)
        {
            if (presented == value) return;
            presented = value;
            AtmospherePresentedV45 = value;
            if (v45StaticBatches != null) v45StaticBatches.gameObject.SetActive(value);
            if (v45ShadowProxies != null) v45ShadowProxies.gameObject.SetActive(value);
            if (v45BoatShadowProxy != null) v45BoatShadowProxy.gameObject.SetActive(value);
            foreach (var r in batchedSourceRenderers)
                if (r != null) r.enabled = !value;
            if (!value)
            {
                SetDistantCasterBudget(false);
                RestorePipelineBudget();
            }
            foreach (var caster in newCasters)
                if (caster != null) caster.shadowCastingMode = value ? ShadowCastingMode.On : ShadowCastingMode.Off;
            if (value)
            {
                SetDistantCasterBudget(true);
                optimizedPipeline = null;
            }
            sun.shadowStrength = priorShadowStrength;
            game.SetWatchLightingV34(game.GameplayV34.State.watch);
            SetTidePoolPresentation(value);
            RefreshView();
        }

        void LateUpdate()
        {
            RefreshView();
        }

        void RefreshView()
        {
            bool outdoors = presented && !game.InRoom;
            bool sailingView = outdoors && !bay.godBuildMode && !game.view.orthographic;
            if (ssaoFeature != null && ssaoFeature.isActive)
                ssaoFeature.SetActive(false);
            ExteriorEffects = sailingView;
            float weight = sailingView ? 1 : 0;
            if (volume.weight != weight) volume.weight = weight;
            bool focusActive = sailingView && !game.OnFoot;
            if (dof.active != focusActive) dof.active = focusActive;
            var focus = game.ActivePosition + Vector3.up * .75f;
            if (focusActive) RefreshFocus(focus);
            else focusCurrent = false;
            RefreshV40Presentation(outdoors);
            if (!lateWorldOptimizedV45 && SeaHarborAndReefUpgradeV27.Active != null && SeaHarborAndReefUpgradeV27.Active.Ready)
                FinalizeLateWorldOptimizationsV45();
            if (v45CoralV311Batches != null && v311CoralRenderersV45.Count > 0)
            {
                var first = v311CoralRenderersV45[0];
                bool wantBatch = outdoors && first.renderer != null && first.renderer.sharedMaterial == first.enhancedMat;
                if (wantBatch != v311BatchesActiveV45)
                {
                    v311BatchesActiveV45 = wantBatch;
                    v45CoralV311Batches.gameObject.SetActive(wantBatch);
                    for (int i = 0; i < v311CoralRenderersV45.Count; i++)
                    {
                        var cr = v311CoralRenderersV45[i].renderer;
                        if (cr != null) cr.enabled = !wantBatch;
                    }
                }
            }
            RefreshCanopyLodsV45(outdoors);
            if (outdoors)
                RefreshVelvetMeshesV442();

            int watch = game.GameplayV34.State.watch;
            bool lightChanged = presented && game.InRoom != previousInRoom;
            previousInRoom = game.InRoom;
            if (lightChanged)
            {
                sun.shadowStrength = priorShadowStrength;
                game.SetWatchLightingV34(watch);
            }
            var cool = MistColors[watch];
            Shader.SetGlobalVector(Coast, sailingView ? new Vector4(focus.x,focus.y,focus.z,watch == 3 ? .44f : 1) : Vector4.zero);
            Shader.SetGlobalColor(Mist, cool);
            if (visual.gameObject.activeSelf != sailingView)
                visual.gameObject.SetActive(sailingView);
            if (!sailingView)
            {
                shaftsCurrent = false;
                return;
            }

            if (shaftWatch != watch)
            {
                shaftWatch = watch;
                var rayColor = daylightBeamColor;
                rayColor.a *= watch == 3 ? 0 : watch == 2 ? .80f : 1f;
                beamMaterial.SetColor(RayColor, rayColor);
                foreach (var shaft in shafts) shaft.gameObject.SetActive(rayColor.a > 0);
                shaftsCurrent = false;
            }
            if (watch == 3 || daylightBeamColor.a <= 0) return;
            var camera = game.view.transform;
            Vector3 direction = sun.transform.forward;
            if (shaftsCurrent && (camera.position - lastShaftCameraPosition).sqrMagnitude < .0001f &&
                (direction - lastShaftDirection).sqrMagnitude < .000001f) return;
            shaftsCurrent = true;
            lastShaftCameraPosition = camera.position;
            lastShaftDirection = direction;
            for (int i = 0; i < shafts.Length; i++)
            {
                var center = Origins[i] + direction * (ShaftDimensions[i].y * .42f);
                var side = Vector3.Cross(direction, camera.position - center).normalized;
                if (side.sqrMagnitude < .01f) side = camera.right;
                shafts[i].SetPositionAndRotation(center, Quaternion.LookRotation(Vector3.Cross(side,-direction),-direction));
            }
        }

        void RefreshFocus(Vector3 boatTarget)
        {
            var view = game.view;
            var camera = view.transform;
            var projection = view.projectionMatrix;
            Vector3 offset = camera.position - boatTarget;
            if (focusCurrent && (boatTarget-lastBoatTarget).sqrMagnitude < 2.25f &&
                (offset-focusCameraOffset).sqrMagnitude < 2.25f &&
                Quaternion.Angle(camera.rotation,focusCameraRotation) < 1.5f && projection == focusProjection) return;

            GeometryUtility.CalculateFrustumPlanes(view,cameraFrustum);
            focusCurrent = true;
            lastBoatTarget = boatTarget;
            focusCameraOffset = offset;
            focusCameraRotation = camera.rotation;
            focusProjection = projection;
            FocusSailingView(boatTarget);
        }

        void CollectFocusLandmarks()
        {
            Transform exterior = game.exterior;
            foreach (var renderer in exterior.GetComponentsInChildren<MeshRenderer>(true))
            {
                for (var node = renderer.transform; node != null && node != exterior; node = node.parent)
                {
                    string name = node.name;
                    if (!name.StartsWith("EN_Pier_Wood_", System.StringComparison.Ordinal) &&
                        !name.StartsWith("V31_NPC_House_", System.StringComparison.Ordinal) &&
                        name != "HeroLighthouse" && !name.Contains("海洋小馆 · 码头入口")) continue;
                    focusLandmarks.Add(renderer);
                    break;
                }
            }
        }

        void FocusSailingView(Vector3 boatTarget)
        {
            var view = game.view;
            var camera = view.transform;
            float boatDepth = Vector3.Dot(boatTarget - camera.position, camera.forward);
            VisibleLandmarkCount = 0;
            if (!(boatDepth > view.nearClipPlane && boatDepth <= view.farClipPlane))
            {
                SubjectNearDepth = SubjectFarDepth = DefaultFocusDistance;
                dof.focusDistance.value = DefaultFocusDistance;
                dof.aperture.value = MinimumAperture;
                return;
            }

            float near = Mathf.Max(1, boatDepth - 2.4f);
            float far = boatDepth + 2.4f;
            var depthAxes = new Vector3(Mathf.Abs(camera.forward.x), Mathf.Abs(camera.forward.y),
                Mathf.Abs(camera.forward.z));
            foreach (var landmark in focusLandmarks)
            {
                if (landmark == null || !landmark.enabled || !landmark.gameObject.activeInHierarchy) continue;
                Bounds bounds = landmark.bounds;
                if ((bounds.center - boatTarget).sqrMagnitude > 42f * 42f ||
                    !GeometryUtility.TestPlanesAABB(cameraFrustum, bounds)) continue;
                float depth = Vector3.Dot(bounds.center - camera.position, camera.forward);
                float extent = Vector3.Dot(bounds.extents, depthAxes);
                near = Mathf.Min(near, Mathf.Max(1, depth - extent));
                far = Mathf.Max(far, depth + extent);
                VisibleLandmarkCount++;
            }

            float focus = 2f * near * far / (near + far);
            float error = (far - near) / (near + far);
            float focalMetres = FocalLengthMm * .001f;
            float safeAperture = FocalLengthMm * focalMetres * error /
                (Mathf.Max(.01f,focus - focalMetres) * MaximumSubjectCoC);
            SubjectNearDepth = near;
            SubjectFarDepth = far;
            dof.focusDistance.value = focus;
            dof.aperture.value = Mathf.Clamp(safeAperture,MinimumAperture,32f);
            dof.gaussianStart.value = Mathf.Max(38f, far + 8f);
            dof.gaussianEnd.value = Mathf.Max(105f, far * 2.5f);
        }

        void ConfigureVolume()
        {
            StartRenderingBudget();
            var camera = game.view.GetUniversalAdditionalCameraData();
            camera.renderPostProcessing = true;
            camera.requiresDepthTexture = true;
            var rig = new GameObject("V37 Coast Lens");
            rig.transform.SetParent(transform, false);
            volume = rig.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.weight = 0;
            volume.priority = 205;
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            volume.sharedProfile = profile;

            var vignette = profile.Add<Vignette>();
            vignette.color.Override(new Color(.04f,.09f,.14f));
            vignette.intensity.Override(.16f);
            vignette.smoothness.Override(.52f);
            var bloom = profile.Add<Bloom>();
            bloom.threshold.Override(1.08f);
            bloom.intensity.Override(.32f);
            bloom.scatter.Override(.68f);
            bloom.tint.Override(new Color(1,.94f,.84f));
            bloom.downscale.Override(BloomDownscaleMode.Quarter);
            bloom.maxIterations.Override(3);
            bloom.skipIterations.Override(1);
            var color = profile.Add<ColorAdjustments>();
            color.postExposure.Override(.07f);
            color.contrast.Override(6f);
            color.saturation.Override(6f);
            dof = profile.Add<DepthOfField>();
            dof.mode.Override(DepthOfFieldMode.Gaussian);
            dof.focusDistance.Override(DefaultFocusDistance);
            dof.focalLength.Override(FocalLengthMm);
            dof.aperture.Override(MinimumAperture);
            dof.gaussianStart.Override(48f);
            dof.gaussianEnd.Override(128f);
            dof.gaussianMaxRadius.Override(.65f);
        }

        void CollectDistantCasters(Transform root)
        {
            if (root == null) return;
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>())
            {
                if (renderer.shadowCastingMode == ShadowCastingMode.Off ||
                    distantCasters.Exists(s => s.renderer == renderer)) continue;
                var bounds = renderer.bounds;
                string label = renderer.name;
                string parentLabel = renderer.transform.parent != null ? renderer.transform.parent.name : "";
                bool submerged = bounds.max.y < SeaLifeRuntime.Sea + .28f && bounds.min.y < SeaLifeRuntime.Sea - .22f;
                bool terrainOrRock = label == "V29_ContinuousContinentalShelf" ||
                                     label.StartsWith("V29_CoastRock_",System.StringComparison.Ordinal) ||
                                     label.StartsWith("V29_OuterBarrier_",System.StringComparison.Ordinal) ||
                                     label.StartsWith("EN_Reef_Rock_",System.StringComparison.Ordinal) ||
                                     label.StartsWith("EN_FineShore_",System.StringComparison.Ordinal) ||
                                     label.StartsWith("EN_Foreground_Rock_",System.StringComparison.Ordinal) ||
                                     label.StartsWith("EN_MapleFoot",System.StringComparison.Ordinal) ||
                                     label.StartsWith("EN_MapleHeadland",System.StringComparison.Ordinal) ||
                                     label.StartsWith("EN_MapleInland",System.StringComparison.Ordinal) ||
                                     label.StartsWith("EN_EcoSubstrate",System.StringComparison.Ordinal) ||
                                     label.Contains("Land_Rock");
                bool coastMapleCanopy = (label == "Leaves" && parentLabel.StartsWith("V29_CoastMaple_",System.StringComparison.Ordinal)) ||
                                        label.StartsWith("EN_RedMaple",System.StringComparison.Ordinal) && label.Contains("Leaves") ||
                                        (label.Contains("Leaves") && HorizontalDistanceSquared(bounds.center, new Vector3(-8f, 0f, 4f)) > 44f * 44f);
                bool microCaster = label.StartsWith("V33_", System.StringComparison.Ordinal) ||
                                   parentLabel.StartsWith("V33_", System.StringComparison.Ordinal) ||
                                   parentLabel.StartsWith("漂流物", System.StringComparison.Ordinal) ||
                                   renderer.GetComponent<SeaLifeFishSwimmerV25>() != null;
                if (!submerged && !terrainOrRock && !coastMapleCanopy && !microCaster) continue;
                distantCasters.Add((renderer, renderer.shadowCastingMode));
            }
        }

        void SetDistantCasterBudget(bool active)
        {
            foreach (var state in distantCasters)
                if (state.renderer != null)
                    state.renderer.shadowCastingMode = active ? ShadowCastingMode.Off : state.mode;
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        struct ProcessPowerThrottlingState
        {
            public uint Version, ControlMask, StateMask;
        }

        [System.Runtime.InteropServices.DllImport("kernel32.dll")]
        static extern System.IntPtr GetCurrentProcess();

        [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)]
        [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
        static extern bool SetPriorityClass(System.IntPtr process, uint priorityClass);

        [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)]
        [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
        static extern bool SetProcessInformation(System.IntPtr process, int infoClass,
            ref ProcessPowerThrottlingState state, uint size);

        static void DisableWindowsEcoQoS()
        {
            try
            {
                var process = GetCurrentProcess();
                SetPriorityClass(process, 0x80u);
                var state = new ProcessPowerThrottlingState { Version = 1, ControlMask = 1, StateMask = 0 };
                SetProcessInformation(process, 4, ref state,
                    (uint)System.Runtime.InteropServices.Marshal.SizeOf<ProcessPowerThrottlingState>());
            }
            catch
            {
            }
        }
#endif

        const BindingFlags RenderFieldFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        void BatchStaticCoastAndReefV45(Transform worldRoot)
        {
            if (worldRoot == null) return;
            var seenCullMats = new HashSet<Material>();
            foreach (var root in new[] { game.world, worldRoot })
            {
                if (root == null) continue;
                foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (r == null || r.sharedMaterials == null) continue;
                    foreach (var m in r.sharedMaterials)
                    {
                        if (m == null || m.shader == null || !seenCullMats.Add(m) || !m.HasProperty("_Cull") || !m.HasProperty("_Mode")) continue;
                        string sn = m.shader.name;
                        if (sn != "Deepsea/V24CoastShowcaseSurface" && sn != "Deepsea/CoastMapleSurface" && sn != "Deepsea/V24CoastMapleSurface") continue;
                        float mode = m.GetFloat("_Mode");
                        if (mode < 3.5f || Mathf.Abs(mode - 8f) < 0.1f)
                        {
                            cullOverrides.Add((m, m.GetFloat("_Cull")));
                            m.SetFloat("_Cull", (float)CullMode.Back);
                        }
                    }
                }
            }
            v45StaticBatches = new GameObject("V45_StaticCoastBatches").transform;
            v45StaticBatches.SetParent(transform, false);

            // Register spatial-grid decimated distant LODs on high-poly underwater photogrammetry rocks (EN_Reef_Rock_*)
            var decimatedSourceCache = new Dictionary<Mesh, Mesh>();
            Mesh GetDecimatedMesh(Mesh src, float gridDivisor, float minCell)
            {
                if (decimatedSourceCache.TryGetValue(src, out var dec)) return dec;
                Vector3 sz = src.bounds.size;
                float maxDim = Mathf.Max(sz.x, Mathf.Max(sz.y, sz.z));
                float cellSz = Mathf.Max(minCell, maxDim / gridDivisor);
                dec = BuildClusteredLodMeshV45(src, cellSz);
                decimatedSourceCache[src] = dec;
                if (dec != src) v40Assets.Add(dec);
                return dec;
            }

            foreach (var root in new[] { game.world, worldRoot })
            {
                if (root == null) continue;
                foreach (var rf in root.GetComponentsInChildren<MeshFilter>())
                {
                    if (rf == null || rf.sharedMesh == null) continue;
                    if (!rf.TryGetComponent<MeshRenderer>(out var rr) || !rr.enabled) continue;
                    string rn = rf.name;
                    if (rn == "EN_FineShore_LOD0" && rf.transform.parent != null)
                    {
                        var s1 = rf.transform.parent.Find("EN_FineShore_LOD1");
                        if (s1 != null && s1.TryGetComponent<MeshFilter>(out var mf1) && mf1.sharedMesh != null &&
                            mf1.sharedMesh.subMeshCount == rf.sharedMesh.subMeshCount)
                        {
                            canopyLodBindings.Add((rf, rf.sharedMesh, mf1.sharedMesh, rr.bounds, false));
                            continue;
                        }
                    }
                    if (!rf.sharedMesh.isReadable || rf.sharedMesh.subMeshCount != 1) continue;
                    bool heavyRock = (rn.StartsWith("EN_Reef_Rock_", System.StringComparison.Ordinal) ||
                                      rn.StartsWith("EN_FineShore_", System.StringComparison.Ordinal) ||
                                      rn.StartsWith("EN_Foam_", System.StringComparison.Ordinal) ||
                                      rn.Contains("Land_Rock") ||
                                      rn.StartsWith("EN_MapleFoot", System.StringComparison.Ordinal) ||
                                      rn.StartsWith("EN_MapleHeadland", System.StringComparison.Ordinal) ||
                                      rn.StartsWith("EN_Foreground_Rock_", System.StringComparison.Ordinal)) &&
                                     rf.sharedMesh.vertexCount >= 2200;
                    bool rimCoral = rr.sharedMaterial != null && rr.sharedMaterial.shader != null &&
                                    rr.sharedMaterial.shader.name == "Deepsea/UnderwaterReefVibrantV27" &&
                                    rr.sharedMaterial.GetFloat("_RimIntensity") > 0.0001f &&
                                    rf.sharedMesh.vertexCount >= 800;
                    if (!heavyRock && !rimCoral) continue;
                    var farLod = heavyRock
                        ? GetDecimatedMesh(rf.sharedMesh, 38f, 0.19f)
                        : GetDecimatedMesh(rf.sharedMesh, 3.6f, 0.26f);
                    if (farLod != rf.sharedMesh)
                        canopyLodBindings.Add((rf, rf.sharedMesh, farLod, rr.bounds, rimCoral));
                }
            }

            var groups = new Dictionary<(Material mat, int cell), List<CombineInstance>>();
            var farGroups = new Dictionary<(Material mat, int cell), List<CombineInstance>>();
            var canonicalReefMats = new Dictionary<int, Material>();
            var tintedMeshCache = new Dictionary<(Mesh mesh, Color32 tint), Mesh>();
            var tempMeshes = new List<Mesh>();

            Mesh GetTintedMesh(Mesh src, Color color)
            {
                Color32 keyCol = color;
                if (tintedMeshCache.TryGetValue((src, keyCol), out var cached)) return cached;
                var clone = Instantiate(src);
                int vc = clone.vertexCount;
                var uv1 = new List<Vector4>(vc);
                var v = new Vector4(color.r, color.g, color.b, 1f);
                for (int i = 0; i < vc; i++) uv1.Add(v);
                clone.SetUVs(1, uv1);
                tintedMeshCache[(src, keyCol)] = clone;
                tempMeshes.Add(clone);
                return clone;
            }

            foreach (var root in new[] { game.world, worldRoot })
            {
                if (root == null) continue;
                foreach (var filter in root.GetComponentsInChildren<MeshFilter>())
                {
                    if (filter == null || filter.sharedMesh == null || !filter.sharedMesh.isReadable) continue;
                    if (!filter.TryGetComponent<MeshRenderer>(out var renderer) || !renderer.enabled ||
                        renderer.sharedMaterial == null || hiddenClutter.Contains(renderer)) continue;

                    string n = filter.name;
                    var srcMat = renderer.sharedMaterial;
                    var shader = srcMat.shader;
                    bool singleSub = filter.sharedMesh.subMeshCount == 1;
                    bool v29Rock = singleSub && (n.StartsWith("V29_CoastRock_",System.StringComparison.Ordinal) ||
                                                 n.StartsWith("V29_OuterBarrier_",System.StringComparison.Ordinal));
                    bool staticReefFlora = singleSub && shader != null && shader.name == "Deepsea/UnderwaterReefVibrantV27" &&
                                           srcMat.GetFloat("_RimIntensity") <= 0.0001f;
                    bool v33StaticProp = (n.StartsWith("V33_",System.StringComparison.Ordinal) &&
                                          !n.StartsWith("V33_Species_",System.StringComparison.Ordinal) &&
                                          !n.Contains("Campfire") && !n.Contains("Fire")) ||
                                         n.StartsWith("V31_ShoreReed_",System.StringComparison.Ordinal);
                    if (!v29Rock && !staticReefFlora && !v33StaticProp) continue;

                    Vector3 c = renderer.bounds.center;
                    int cell = (Mathf.FloorToInt(c.x / 28f) + 64) * 128 + (Mathf.FloorToInt(c.z / 28f) + 64);

                    if (staticReefFlora)
                    {
                        bool isKelp = srcMat.GetFloat("_IsKelp") > 0.5f;
                        int band = isKelp ? -1 : Mathf.RoundToInt(srcMat.GetFloat("_PaletteBand"));
                        int swayKey = Mathf.RoundToInt(srcMat.GetFloat("_SwayAmplitude") * 100f);
                        int bucketId = (isKelp ? 1000 : 2000 + band * 64) + swayKey;
                        if (!canonicalReefMats.TryGetValue(bucketId, out var batchMat))
                        {
                            batchMat = new Material(srcMat) { name = "V45_ReefCanonical_" + bucketId };
                            batchMat.SetColor("_BaseColor", Color.white);
                            batchMat.SetFloat("_UseUv1Tint", 1f);
                            canonicalReefMats[bucketId] = batchMat;
                            v40Assets.Add(batchMat);
                        }
                        var key = (batchMat, cell);
                        if (!groups.TryGetValue(key, out var list))
                        {
                            list = new List<CombineInstance>(24);
                            groups[key] = list;
                        }
                        Color baseTint = srcMat.GetColor("_BaseColor");
                        Matrix4x4 l2w = filter.transform.localToWorldMatrix;
                        list.Add(new CombineInstance
                        {
                            mesh = GetTintedMesh(filter.sharedMesh, baseTint),
                            transform = l2w
                        });
                        if (!farGroups.TryGetValue(key, out var farList))
                        {
                            farList = new List<CombineInstance>(24);
                            farGroups[key] = farList;
                        }
                        Mesh decFlora = filter.sharedMesh.vertexCount > 140
                            ? GetDecimatedMesh(filter.sharedMesh, 3.6f, 0.26f)
                            : filter.sharedMesh;
                        farList.Add(new CombineInstance
                        {
                            mesh = GetTintedMesh(decFlora, baseTint),
                            transform = l2w
                        });
                    }
                    else
                    {
                        var mats = renderer.sharedMaterials;
                        int subCount = Mathf.Min(filter.sharedMesh.subMeshCount, mats.Length);
                        for (int sub = 0; sub < subCount; sub++)
                        {
                            if (mats[sub] == null) continue;
                            var key = (mats[sub], cell);
                            if (!groups.TryGetValue(key, out var list))
                            {
                                list = new List<CombineInstance>(16);
                                groups[key] = list;
                            }
                            list.Add(new CombineInstance
                            {
                                mesh = filter.sharedMesh,
                                subMeshIndex = sub,
                                transform = filter.transform.localToWorldMatrix
                            });
                        }
                    }
                    renderer.enabled = false;
                    batchedSourceRenderers.Add(renderer);
                }
            }

            int batchIndex = 0;
            foreach (var kv in groups)
            {
                if (kv.Value.Count == 0) continue;
                var combined = new Mesh
                {
                    name = "V45_CoastCell_" + batchIndex + "_" + kv.Key.mat.name,
                    indexFormat = IndexFormat.UInt32
                };
                combined.CombineMeshes(kv.Value.ToArray(), true, true);
                var go = new GameObject(combined.name);
                go.transform.SetParent(v45StaticBatches, false);
                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = combined;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = kv.Key.mat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = true;
                v40Assets.Add(combined);
                if (farGroups.TryGetValue(kv.Key, out var farList) && farList.Count > 0)
                {
                    var farCombined = new Mesh
                    {
                        name = combined.name + "_Far",
                        indexFormat = IndexFormat.UInt32
                    };
                    farCombined.CombineMeshes(farList.ToArray(), true, true);
                    v40Assets.Add(farCombined);
                    canopyLodBindings.Add((mf, combined, farCombined, mr.bounds, true));
                }
                batchIndex++;
            }
            foreach (var tm in tempMeshes) Destroy(tm);
        }

        void FinalizeLateWorldOptimizationsV45()
        {
            lateWorldOptimizedV45 = true;
            var knownMats = new HashSet<Material>();
            foreach (var co in cullOverrides) if (co.mat != null) knownMats.Add(co.mat);

            foreach (var r in game.exterior.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r == null) continue;
                if (r.shadowCastingMode != ShadowCastingMode.Off &&
                    r.shadowCastingMode != ShadowCastingMode.ShadowsOnly &&
                    !newCasters.Contains(r) &&
                    !distantCasters.Exists(s => s.renderer == r))
                {
                    string rl = r.name;
                    if (rl == "EN_Pier_Wood_04_LOD0" && v45ShadowProxies != null)
                    {
                        var pb = r.bounds;
                        var pierProxy = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        Destroy(pierProxy.GetComponent<Collider>());
                        pierProxy.name = "V45_PierShadowProxy";
                        pierProxy.transform.SetParent(v45ShadowProxies, false);
                        pierProxy.transform.position = new Vector3(pb.center.x, Mathf.Max(SeaLifeRuntime.Sea + 0.65f, pb.center.y * 0.65f), pb.center.z);
                        pierProxy.transform.rotation = r.transform.rotation;
                        pierProxy.transform.localScale = new Vector3(Mathf.Max(2.2f, pb.size.x * 0.72f), 0.42f, Mathf.Max(2.2f, pb.size.z * 0.78f));
                        var ppr = pierProxy.GetComponent<MeshRenderer>();
                        ppr.sharedMaterial = Resources.Load<Material>("CoastRefinement/Wood") ?? r.sharedMaterial;
                        ppr.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                        ppr.receiveShadows = false;
                    }
                    distantCasters.Add((r, r.shadowCastingMode));
                    if (presented) r.shadowCastingMode = ShadowCastingMode.Off;
                }
                if (r.name == "V29_DeepFloor" && deepFloorRendererV45 == null && r.sharedMaterial != null)
                {
                    deepFloorRendererV45 = r;
                    deepFloorOriginalMatV45 = r.sharedMaterial;
                    deepFloorOrderedMatV45 = new Material(deepFloorOriginalMatV45)
                    {
                        name = deepFloorOriginalMatV45.name + "_EarlyZOrder",
                        renderQueue = 2002
                    };
                    deepFloorOrderedMatV45.SetFloat("_Cull", (float)CullMode.Back);
                    v40Assets.Add(deepFloorOrderedMatV45);
                    if (v40Presented) r.sharedMaterial = deepFloorOrderedMatV45;
                }
                var mats = r.sharedMaterials;
                if (mats == null) continue;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null || m.shader == null || !knownMats.Add(m) || !m.HasProperty("_Cull") || !m.HasProperty("_Mode")) continue;
                    string sn = m.shader.name;
                    if (sn != "Deepsea/V24CoastShowcaseSurface" && sn != "Deepsea/CoastMapleSurface" && sn != "Deepsea/V24CoastMapleSurface") continue;
                    float mode = m.GetFloat("_Mode");
                    if (mode < 3.5f || Mathf.Abs(mode - 8f) < 0.1f)
                    {
                        cullOverrides.Add((m, m.GetFloat("_Cull")));
                        if (v40Presented) m.SetFloat("_Cull", (float)CullMode.Back);
                    }
                }
            }

            // Also batch static late-initialized V27 reef flora & static bark meshes into V45_StaticCoastBatches
            if (v45StaticBatches == null) return;
            var lateGroups = new Dictionary<(Material mat, int cell), List<CombineInstance>>();
            var lateFarGroups = new Dictionary<(Material mat, int cell), List<CombineInstance>>();
            var lateDecCache = new Dictionary<Mesh, Mesh>();
            foreach (var mf in game.exterior.GetComponentsInChildren<MeshFilter>())
            {
                if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable || mf.sharedMesh.subMeshCount != 1) continue;
                if (!mf.TryGetComponent<MeshRenderer>(out var mr) || !mr.enabled || mr.sharedMaterial == null) continue;
                if (mf.transform.IsChildOf(v45StaticBatches) || mf.transform.IsChildOf(inlandScenery) ||
                    mf.transform.IsChildOf(visual) || (game.boat != null && mf.transform.IsChildOf(game.boat)) ||
                    (game.walker != null && mf.transform.IsChildOf(game.walker))) continue;
                if (batchedSourceRenderers.Contains(mr) || hiddenClutter.Contains(mr) || focusLandmarks.Contains(mr)) continue;
                if (tidePool != null && mf == tidePool) continue;
                bool underDynamicPivot = false;
                for (var anc = mf.transform; anc != null && anc != game.exterior; anc = anc.parent)
                {
                    string an = anc.name;
                    if (an.Contains("Pivot") || an.Contains("漂流物") || an.Contains("鱼") ||
                        an.Contains("Salvage") || an.Contains("Fishing") || anc.GetComponent<Light>() != null)
                    {
                        underDynamicPivot = true;
                        break;
                    }
                }
                if (underDynamicPivot) continue;

                string n = mf.name;
                string pn = mf.transform.parent != null ? mf.transform.parent.name : "";
                bool lateV27Reef = n.StartsWith("EN_Coral_", System.StringComparison.Ordinal) ||
                                   n.StartsWith("EN_Kelp_", System.StringComparison.Ordinal) ||
                                   n.StartsWith("V27_ShowcaseCoralCluster_", System.StringComparison.Ordinal) ||
                                   n.StartsWith("V27_ShowcaseGiantKelp_", System.StringComparison.Ordinal) ||
                                   n.StartsWith("V27_CatenaryRope_", System.StringComparison.Ordinal) ||
                                   n == "V27_PierBarrelsAndCrates" ||
                                   pn == "V27_PierHeadLanternAndCargo" ||
                                   pn == "V27_GalleryTimberEaves" ||
                                   pn == "栈桥旁潮池";
                bool staticMapleBark = (n == "Bark" && pn.StartsWith("V29_CoastMaple_", System.StringComparison.Ordinal)) ||
                                       (n.StartsWith("EN_RedMaple", System.StringComparison.Ordinal) && n.EndsWith("_Bark_LOD0", System.StringComparison.Ordinal));
                bool staticVillageWood = n.StartsWith("Forecourt", System.StringComparison.Ordinal) ||
                                         n.StartsWith("ShoreAccess", System.StringComparison.Ordinal) ||
                                         n.StartsWith("SlipwayRootedPile_", System.StringComparison.Ordinal) ||
                                         n.StartsWith("V31_BeachedDriftwood_", System.StringComparison.Ordinal) ||
                                         pn == "V31_SupportedShoreAccess" ||
                                         pn == "V33_WorkingVillage";
                if (!lateV27Reef && !staticMapleBark && !staticVillageWood) continue;
                if (mr.shadowCastingMode != ShadowCastingMode.Off) continue;

                Vector3 c = mr.bounds.center;
                int cell = (Mathf.FloorToInt(c.x / 28f) + 64) * 128 + (Mathf.FloorToInt(c.z / 28f) + 64);
                var key = (mr.sharedMaterial, cell);
                if (!lateGroups.TryGetValue(key, out var list))
                {
                    list = new List<CombineInstance>(16);
                    lateGroups[key] = list;
                }
                if (!lateFarGroups.TryGetValue(key, out var farList))
                {
                    farList = new List<CombineInstance>(16);
                    lateFarGroups[key] = farList;
                }
                Matrix4x4 l2w = mf.transform.localToWorldMatrix;
                list.Add(new CombineInstance { mesh = mf.sharedMesh, transform = l2w });
                Mesh decLate = mf.sharedMesh;
                if (mf.sharedMesh.vertexCount > 450)
                {
                    if (!lateDecCache.TryGetValue(mf.sharedMesh, out decLate))
                    {
                        decLate = BuildClusteredLodMeshV45(mf.sharedMesh, staticMapleBark ? 0.16f : 0.11f);
                        lateDecCache[mf.sharedMesh] = decLate;
                        if (decLate != mf.sharedMesh) v40Assets.Add(decLate);
                    }
                }
                farList.Add(new CombineInstance { mesh = decLate, transform = l2w });
                if (presented) mr.enabled = false;
                batchedSourceRenderers.Add(mr);
            }

            int idx = 0;
            foreach (var kv in lateGroups)
            {
                if (kv.Value.Count == 0) continue;
                var comb = new Mesh
                {
                    name = "V45_LateCell_" + idx + "_" + kv.Key.mat.name,
                    indexFormat = IndexFormat.UInt32
                };
                comb.CombineMeshes(kv.Value.ToArray(), true, true);
                var go = new GameObject(comb.name);
                go.transform.SetParent(v45StaticBatches, false);
                var lmf = go.AddComponent<MeshFilter>();
                lmf.sharedMesh = comb;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = kv.Key.mat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = true;
                v40Assets.Add(comb);
                if (lateFarGroups.TryGetValue(kv.Key, out var farL) && farL.Count > 0)
                {
                    var farComb = new Mesh { name = comb.name + "_Far", indexFormat = IndexFormat.UInt32 };
                    farComb.CombineMeshes(farL.ToArray(), true, true);
                    v40Assets.Add(farComb);
                    canopyLodBindings.Add((lmf, comb, farComb, mr.bounds, kv.Key.mat.shader.name == "Deepsea/UnderwaterReefVibrantV27"));
                }
                idx++;
            }

            // Build adaptive spatial batches for the 62 V311 enhanced corals (auto-restores individual renderers during v311-baseline)
            var v311Full = new Dictionary<(Material mat, int cell), List<CombineInstance>>();
            var v311Far = new Dictionary<(Material mat, int cell), List<CombineInstance>>();
            var v311DecCache = new Dictionary<Mesh, Mesh>();
            foreach (var mf in game.world.GetComponentsInChildren<MeshFilter>())
            {
                if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable || mf.sharedMesh.subMeshCount != 1) continue;
                if (!mf.TryGetComponent<MeshRenderer>(out var mr) || !mr.enabled || mr.sharedMaterial == null) continue;
                if (!mr.sharedMaterial.name.StartsWith("V311_", System.StringComparison.Ordinal)) continue;

                v311CoralRenderersV45.Add((mr, mr.sharedMaterial));
                Vector3 c = mr.bounds.center;
                int cell = (Mathf.FloorToInt(c.x / 28f) + 64) * 128 + (Mathf.FloorToInt(c.z / 28f) + 64);
                var key = (mr.sharedMaterial, cell);
                if (!v311Full.TryGetValue(key, out var fl))
                {
                    fl = new List<CombineInstance>(16);
                    v311Full[key] = fl;
                }
                if (!v311Far.TryGetValue(key, out var dl))
                {
                    dl = new List<CombineInstance>(16);
                    v311Far[key] = dl;
                }
                Matrix4x4 l2w = mf.transform.localToWorldMatrix;
                fl.Add(new CombineInstance { mesh = mf.sharedMesh, transform = l2w });
                if (!v311DecCache.TryGetValue(mf.sharedMesh, out var decM))
                {
                    Vector3 sz = mf.sharedMesh.bounds.size;
                    float cellSz = Mathf.Max(0.26f, Mathf.Max(sz.x, Mathf.Max(sz.y, sz.z)) / 3.6f);
                    decM = BuildClusteredLodMeshV45(mf.sharedMesh, cellSz);
                    v311DecCache[mf.sharedMesh] = decM;
                    if (decM != mf.sharedMesh) v40Assets.Add(decM);
                }
                dl.Add(new CombineInstance { mesh = decM, transform = l2w });
            }
            if (v311Full.Count > 0)
            {
                v45CoralV311Batches = new GameObject("V45_V311CoralBatches").transform;
                v45CoralV311Batches.SetParent(transform, false);
                int vIdx = 0;
                foreach (var kv in v311Full)
                {
                    var fullComb = new Mesh { name = "V45_V311Cell_" + vIdx, indexFormat = IndexFormat.UInt32 };
                    fullComb.CombineMeshes(kv.Value.ToArray(), true, true);
                    var farComb = new Mesh { name = "V45_V311Cell_" + vIdx + "_Far", indexFormat = IndexFormat.UInt32 };
                    farComb.CombineMeshes(v311Far[kv.Key].ToArray(), true, true);
                    var go = new GameObject(fullComb.name);
                    go.transform.SetParent(v45CoralV311Batches, false);
                    var cmf = go.AddComponent<MeshFilter>();
                    cmf.sharedMesh = fullComb;
                    var cmr = go.AddComponent<MeshRenderer>();
                    cmr.sharedMaterial = kv.Key.mat;
                    cmr.shadowCastingMode = ShadowCastingMode.Off;
                    cmr.receiveShadows = true;
                    v40Assets.Add(fullComb);
                    v40Assets.Add(farComb);
                    canopyLodBindings.Add((cmf, fullComb, farComb, cmr.bounds, true));
                    vIdx++;
                }
                v45CoralV311Batches.gameObject.SetActive(false);
            }

            var cabinDecCache = new Dictionary<Mesh, Mesh>();
            foreach (var mf in game.exterior.GetComponentsInChildren<MeshFilter>())
            {
                if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable || mf.sharedMesh.vertexCount < 2500) continue;
                if (!mf.TryGetComponent<MeshRenderer>(out var mr) || !mr.enabled) continue;
                bool isCabin = mf.name.StartsWith("Authored_Village_", System.StringComparison.Ordinal) ||
                               mf.sharedMesh.name.StartsWith("Village_V32_", System.StringComparison.Ordinal);
                bool isSkirtOrBoat = mf.name == "GroundedSeaStoneSkirt" || mf.name == "Rowboat";
                if (!isCabin && !isSkirtOrBoat) continue;
                float cellSz = mf.name == "Rowboat" ? 0.068f : mf.name == "GroundedSeaStoneSkirt" ? 0.125f : 0.105f;
                if (!cabinDecCache.TryGetValue(mf.sharedMesh, out var decCabin))
                {
                    decCabin = BuildClusteredLodMeshV45(mf.sharedMesh, cellSz);
                    cabinDecCache[mf.sharedMesh] = decCabin;
                    if (decCabin != mf.sharedMesh) v40Assets.Add(decCabin);
                }
                if (decCabin == mf.sharedMesh) continue;
                if (isCabin)
                    distantCabinLodBindingsV45.Add((mf, mf.sharedMesh, decCabin, mr.bounds));
                else
                    canopyLodBindings.Add((mf, mf.sharedMesh, decCabin, mr.bounds, false));

                if (mf.name == "Rowboat" && v45BoatShadowProxy == null)
                {
                    var pCube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Destroy(pCube.GetComponent<Collider>());
                    pCube.name = "V45_BoatShadowProxy";
                    pCube.transform.SetParent(mf.transform.parent, false);
                    pCube.transform.localPosition = new Vector3(0f, 0.36f, 0f);
                    pCube.transform.localScale = new Vector3(1.38f, 0.52f, 3.25f);
                    var pr = pCube.GetComponent<MeshRenderer>();
                    pr.sharedMaterial = Resources.Load<Material>("CoastRefinement/Wood") ?? mr.sharedMaterial;
                    pr.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                    pr.receiveShadows = false;
                    v45BoatShadowProxy = pCube.transform;
                }
            }

            // Partition the monolithic 260x280 continental shelf & 136x136 ocean grid into 6x6 spatial frustum-culled tiles
            foreach (var mf in game.exterior.GetComponentsInChildren<MeshFilter>())
            {
                if (mf == null || mf.sharedMesh == null || !mf.TryGetComponent<MeshRenderer>(out var mr)) continue;
                if (mf.name == "V29_ContinuousContinentalShelf" && v45ShelfTiles == null && mf.sharedMesh.vertexCount == 261 * 281)
                {
                    shelfSourceRendererV45 = mr;
                    v45ShelfTiles = BuildGridTileHierarchyV45("V45_ShelfTiles", mf, mr.sharedMaterial, 260, 280, 6, 6, 0f, shelfTileRenderersV45);
                }
                else if (mf.name == "ShowcaseWater" && v45WaterTiles == null && mf.sharedMesh.vertexCount == 137 * 137)
                {
                    waterSourceRendererV45 = mr;
                    v45WaterTiles = BuildGridTileHierarchyV45("V45_WaterTiles", mf, mr.sharedMaterial, 136, 136, 6, 6, 2.2f, waterTileRenderersV45);
                }
            }
        }

        Transform BuildGridTileHierarchyV45(string groupName, MeshFilter srcFilter, Material mat, int nx, int nz,
            int tilesX, int tilesZ, float boundsPadY, List<MeshRenderer> outRenderers)
        {
            var root = new GameObject(groupName).transform;
            root.SetParent(transform, false);
            root.SetPositionAndRotation(srcFilter.transform.position, srcFilter.transform.rotation);
            root.localScale = srcFilter.transform.lossyScale;

            var src = srcFilter.sharedMesh;
            var srcVerts = src.vertices;
            var srcNorms = src.normals;
            var srcUvs = src.uv;
            var srcCols = src.colors;
            bool hasNorm = srcNorms != null && srcNorms.Length == srcVerts.Length;
            bool hasUv = srcUvs != null && srcUvs.Length == srcVerts.Length;
            bool hasCol = srcCols != null && srcCols.Length == srcVerts.Length;
            int stride = nx + 1;

            for (int tz = 0; tz < tilesZ; tz++)
            {
                int z0 = (tz * nz) / tilesZ;
                int z1 = ((tz + 1) * nz) / tilesZ;
                int cz = z1 - z0;
                for (int tx = 0; tx < tilesX; tx++)
                {
                    int x0 = (tx * nx) / tilesX;
                    int x1 = ((tx + 1) * nx) / tilesX;
                    int cx = x1 - x0;
                    int vc = (cx + 1) * (cz + 1);
                    var tv = new Vector3[vc];
                    var tn = hasNorm ? new Vector3[vc] : null;
                    var tuv = hasUv ? new Vector2[vc] : null;
                    var tc = hasCol ? new Color[vc] : null;
                    int k = 0;
                    for (int z = z0; z <= z1; z++)
                    for (int x = x0; x <= x1; x++)
                    {
                        int si = z * stride + x;
                        tv[k] = srcVerts[si];
                        if (hasNorm) tn[k] = srcNorms[si];
                        if (hasUv) tuv[k] = srcUvs[si];
                        if (hasCol) tc[k] = srcCols[si];
                        k++;
                    }
                    var tt = new int[cx * cz * 6];
                    int ti = 0, row = cx + 1;
                    for (int z = 0; z < cz; z++)
                    for (int x = 0; x < cx; x++)
                    {
                        int a = z * row + x, b = a + 1, c = a + row, d = c + 1;
                        tt[ti++] = a; tt[ti++] = c; tt[ti++] = b;
                        tt[ti++] = b; tt[ti++] = c; tt[ti++] = d;
                    }
                    var tileMesh = new Mesh { name = groupName + "_" + tx + "_" + tz };
                    tileMesh.vertices = tv;
                    if (hasNorm) tileMesh.normals = tn;
                    if (hasUv) tileMesh.uv = tuv;
                    if (hasCol) tileMesh.colors = tc;
                    tileMesh.triangles = tt;
                    tileMesh.RecalculateBounds();
                    if (boundsPadY > 0f)
                    {
                        var b = tileMesh.bounds;
                        b.Expand(new Vector3(1.2f, boundsPadY * 2f, 1.2f));
                        tileMesh.bounds = b;
                    }
                    v40Assets.Add(tileMesh);
                    var go = new GameObject(tileMesh.name);
                    go.transform.SetParent(root, false);
                    go.AddComponent<MeshFilter>().sharedMesh = tileMesh;
                    var tr = go.AddComponent<MeshRenderer>();
                    tr.sharedMaterial = mat;
                    tr.shadowCastingMode = ShadowCastingMode.Off;
                    tr.receiveShadows = srcFilter.GetComponent<MeshRenderer>().receiveShadows;
                    outRenderers?.Add(tr);
                }
            }
            root.gameObject.SetActive(false);
            return root;
        }

        static Mesh BuildClusteredLodMeshV45(Mesh src, float cellSize)
        {
            var srcVerts = src.vertices;
            int vc = srcVerts.Length;
            int subCount = src.subMeshCount;
            if (vc < 180 || subCount < 1) return src;
            var srcNorms = src.normals;
            bool hasNorm = srcNorms != null && srcNorms.Length == vc;
            var srcUv = src.uv;
            bool hasUv = srcUv != null && srcUv.Length == vc;
            var srcCols = src.colors;
            bool hasCol = srcCols != null && srcCols.Length == vc;
            Vector3 bMin = src.bounds.min;

            var srcSubTris = new int[subCount][];
            int totalSrcIndices = 0;
            for (int s = 0; s < subCount; s++)
            {
                srcSubTris[s] = src.GetTriangles(s);
                totalSrcIndices += srcSubTris[s].Length;
            }
            if (totalSrcIndices < 24) return src;

            float curCell = cellSize;
            for (int attempt = 0; attempt < 5; attempt++)
            {
                float inv = 1f / Mathf.Max(0.003f, curCell);
                var cellMap = new Dictionary<long, int>(vc / 4 + 8);
                var remap = new int[vc];
                var outVerts = new List<Vector3>(vc / 4 + 8);
                var outNorms = hasNorm ? new List<Vector3>(vc / 4 + 8) : null;
                var outUv = hasUv ? new List<Vector2>(vc / 4 + 8) : null;
                var outCols = hasCol ? new List<Color>(vc / 4 + 8) : null;
                var counts = new List<int>(vc / 4 + 8);

                for (int i = 0; i < vc; i++)
                {
                    Vector3 p = srcVerts[i];
                    long gx = (long)Mathf.FloorToInt((p.x - bMin.x) * inv) & 0xFFFFFL;
                    long gy = (long)Mathf.FloorToInt((p.y - bMin.y) * inv) & 0xFFFFFL;
                    long gz = (long)Mathf.FloorToInt((p.z - bMin.z) * inv) & 0xFFFFFL;
                    long key = (gx << 40) | (gy << 20) | gz;
                    if (!cellMap.TryGetValue(key, out int idx))
                    {
                        idx = outVerts.Count;
                        cellMap[key] = idx;
                        outVerts.Add(p);
                        if (hasNorm) outNorms.Add(srcNorms[i]);
                        if (hasUv) outUv.Add(srcUv[i]);
                        if (hasCol) outCols.Add(srcCols[i]);
                        counts.Add(1);
                    }
                    else
                    {
                        outVerts[idx] += p;
                        if (hasNorm) outNorms[idx] += srcNorms[i];
                        counts[idx]++;
                    }
                    remap[i] = idx;
                }

                var outSubTris = new List<int>[subCount];
                int nonDegenIndices = 0, totalOutIndices = 0;
                for (int s = 0; s < subCount; s++)
                {
                    var srcTris = srcSubTris[s];
                    var list = new List<int>(srcTris.Length / 3 + 3);
                    for (int t = 0; t < srcTris.Length; t += 3)
                    {
                        int a = remap[srcTris[t]];
                        int b = remap[srcTris[t + 1]];
                        int c = remap[srcTris[t + 2]];
                        if (a == b || b == c || a == c) continue;
                        list.Add(a);
                        list.Add(b);
                        list.Add(c);
                    }
                    nonDegenIndices += list.Count;
                    if (list.Count == 0 && srcTris.Length >= 3)
                    {
                        list.Add(remap[srcTris[0]]);
                        list.Add(remap[Mathf.Min(1, srcTris.Length - 1)]);
                        list.Add(remap[Mathf.Min(2, srcTris.Length - 1)]);
                    }
                    outSubTris[s] = list;
                    totalOutIndices += list.Count;
                }

                if (nonDegenIndices < 24)
                {
                    curCell *= 0.52f;
                    continue;
                }
                if (totalOutIndices >= totalSrcIndices * 0.96f) return src;

                for (int i = 0; i < outVerts.Count; i++)
                {
                    float invC = 1f / counts[i];
                    outVerts[i] *= invC;
                    if (hasNorm)
                    {
                        Vector3 n = outNorms[i];
                        outNorms[i] = n.sqrMagnitude > 0.00001f ? n.normalized : Vector3.up;
                    }
                }

                var lod = new Mesh
                {
                    name = src.name + "_V45LOD",
                    indexFormat = outVerts.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16,
                    subMeshCount = subCount
                };
                lod.SetVertices(outVerts);
                if (hasNorm) lod.SetNormals(outNorms);
                if (hasUv) lod.SetUVs(0, outUv);
                if (hasCol) lod.SetColors(outCols);
                for (int s = 0; s < subCount; s++)
                    lod.SetTriangles(outSubTris[s], s, false);
                if (!hasNorm) lod.RecalculateNormals();
                lod.bounds = src.bounds;
                return lod;
            }
            return src;
        }

        void StartRenderingBudget()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            DisableWindowsEcoQoS();
#endif
            priorVSyncCount = QualitySettings.vSyncCount;
            priorTargetFrameRate = Application.targetFrameRate;
            priorLodBias = QualitySettings.lodBias;
            priorAnisotropicFiltering = QualitySettings.anisotropicFiltering;
            renderingBudgetActive = true;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
            RenderPipelineManager.beginContextRendering += ApplyRenderingBudget;
        }

        void SetRenderField(object owner, string name, object value)
        {
            var field = owner.GetType().GetField(name, RenderFieldFlags);
            if (field == null) return;
            if (field.FieldType.IsEnum && !(value is System.Enum))
                value = System.Enum.ToObject(field.FieldType, value);
            var original = field.GetValue(owner);
            if (Equals(original, value)) return;
            pipelineOverrides.Add((owner, field, original));
            field.SetValue(owner, value);
        }

        void ApplyRenderingBudget(ScriptableRenderContext context, List<Camera> cameras)
        {
            if (!presented) return;
            var pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (pipeline == optimizedPipeline || pipeline == null) return;
            RestorePipelineBudget();
            optimizedPipeline = pipeline;
            // Native 1.0 renderScale and native 2.0 lodBias preserved; switch from 4x MSAA resolve to crisp native 1x + fused FXAA
            SetRenderField(pipeline, "m_MSAA", 1);
            SetRenderField(pipeline, "m_OpaqueDownsampling", Downsampling._2xBilinear);
            SetRenderField(pipeline, "m_ShadowCascadeCount", 1);
            SetRenderField(pipeline, "m_ShadowDistance", 120f);
            SetRenderField(pipeline, "m_MainLightShadowmapResolution", 1024);
            SetRenderField(pipeline, "m_AdditionalLightsRenderingMode", 0);
            SetRenderField(pipeline, "m_AdditionalLightsPerObjectLimit", 0);
            SetRenderField(pipeline, "m_ColorGradingLutSize", 16);
            SetRenderField(pipeline, "m_UseFastSRGBLinearConversion", true);
            if (game != null && game.view != null)
            {
                budgetedCameraData = game.view.GetUniversalAdditionalCameraData();
                if (budgetedCameraData != null)
                {
                    priorAntialiasing = budgetedCameraData.antialiasing;
                    budgetedCameraData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
                }
            }
            foreach (var vol in FindObjectsOfType<Volume>())
            {
                if (vol == null || vol == volume || vol.sharedProfile == null) continue;
                if (vol.sharedProfile.TryGet<Bloom>(out var baseBloom) && baseBloom != null)
                {
                    bloomOverridesV45.Add((baseBloom, baseBloom.downscale.value, baseBloom.maxIterations.value));
                    baseBloom.downscale.value = BloomDownscaleMode.Quarter;
                    baseBloom.maxIterations.value = 3;
                }
            }
            var renderers = typeof(UniversalRenderPipelineAsset).GetField("m_RendererDataList", RenderFieldFlags)
                ?.GetValue(pipeline) as ScriptableRendererData[];
            if (renderers != null)
            {
                foreach (var entry in renderers)
                {
                    if (!(entry is UniversalRendererData renderer) || renderer == null) continue;
                    foreach (var feature in renderer.rendererFeatures)
                    {
                        if (feature == null || !feature.GetType().Name.Contains("AmbientOcclusion")) continue;
                        ssaoFeature = feature;
                        ssaoOriginalActive = feature.isActive;
                        feature.SetActive(false);
                    }
                }
            }
            Debug.Log($"V45_BUDGET_OK msaa={pipeline.msaaSampleCount} shadowRes={pipeline.mainLightShadowmapResolution} ssaoOff={(ssaoFeature != null && !ssaoFeature.isActive)}");
        }

        void RestorePipelineBudget()
        {
            for (int i = bloomOverridesV45.Count - 1; i >= 0; i--)
            {
                var bo = bloomOverridesV45[i];
                if (bo.bloom != null)
                {
                    bo.bloom.downscale.value = bo.downscale;
                    bo.bloom.maxIterations.value = bo.maxIter;
                }
            }
            bloomOverridesV45.Clear();
            if (budgetedCameraData != null)
            {
                budgetedCameraData.antialiasing = priorAntialiasing;
                budgetedCameraData = null;
            }
            if (ssaoFeature != null)
            {
                ssaoFeature.SetActive(ssaoOriginalActive);
                ssaoFeature = null;
            }
            if (optimizedPipeline == null && pipelineOverrides.Count == 0) return;
            for (int i = pipelineOverrides.Count - 1; i >= 0; i--)
            {
                var state = pipelineOverrides[i];
                state.field.SetValue(state.owner, state.value);
            }
            pipelineOverrides.Clear();
            optimizedPipeline = null;
        }

        void BuildContactShade(Transform roots)
        {
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            var masks = new List<Color32>();
            v45ShadowProxies = new GameObject("V45_HouseShadowProxies").transform;
            v45ShadowProxies.SetParent(game.exterior, false);
            var tempCube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var houseProxyMesh = tempCube.GetComponent<MeshFilter>().sharedMesh;
            Destroy(tempCube);
            var houseProxyMat = Resources.Load<Material>("CoastRefinement/Wood") ?? Resources.Load<Material>("CoastMaple/Limestone");

            foreach (var root in new[] { game.world, roots })
            {
                foreach (var target in root.GetComponentsInChildren<Transform>())
                {
                    string label = target.name;
                    if (IsLegacyPine(target)) continue;
                    bool tree = label.StartsWith("V29_CoastMaple_") ||
                                label.StartsWith("Maple_") || label.StartsWith("BlackPine_");
                    bool rock = label.StartsWith("V29_CoastRock_");
                    bool tower = label == "HeroLighthouse" || label == "灯塔";
                    bool house = label.StartsWith("V31_NPC_House_");
                    if (!tree && !rock && !house && !tower) continue;
                    var position = target.position;
                    if (position.y < SeaLifeRuntime.Sea - 1.3f) continue;
                    if (tower)
                    {
                        foreach (var renderer in target.GetComponentsInChildren<MeshRenderer>())
                        {
                            if (renderer.shadowCastingMode != ShadowCastingMode.Off) continue;
                            renderer.shadowCastingMode = ShadowCastingMode.On;
                            newCasters.Add(renderer);
                        }
                    }
                    else if (house && houseProxyMesh != null && houseProxyMat != null)
                    {
                        Bounds hb = default;
                        bool hasHb = false;
                        foreach (var renderer in target.GetComponentsInChildren<MeshRenderer>())
                        {
                            if (!renderer.enabled) continue;
                            if (!hasHb) { hb = renderer.bounds; hasHb = true; }
                            else hb.Encapsulate(renderer.bounds);
                        }
                        if (hasHb)
                        {
                            var proxy = new GameObject("V45_HouseShadow_" + label);
                            proxy.transform.SetParent(v45ShadowProxies, false);
                            proxy.transform.SetPositionAndRotation(hb.center, target.rotation);
                            proxy.transform.localScale = new Vector3(
                                Mathf.Max(2.2f, hb.size.x * 0.72f),
                                Mathf.Max(2.0f, hb.size.y * 0.76f),
                                Mathf.Max(2.2f, hb.size.z * 0.72f));
                            proxy.AddComponent<MeshFilter>().sharedMesh = houseProxyMesh;
                            var pr = proxy.AddComponent<MeshRenderer>();
                            pr.sharedMaterial = houseProxyMat;
                            pr.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                            pr.receiveShadows = false;
                        }
                    }
                    if (Contacts >= MaximumContacts) continue;
                    float y = coast.HeightAt(position.x,position.z);
                    if (y < SeaLifeRuntime.Sea + .35f) continue;
                    float radius = rock ? Mathf.Clamp(target.lossyScale.x * .52f,.85f,1.8f) : house || tower ? 2.4f : .95f;
                    AddGroundPatch(position,radius,vertices,uv,triangles,masks);
                    Contacts++;
                }
            }
            if (Contacts == 0) return;
            shadeMesh = new Mesh { name = "V37 Ground Contacts" };
            shadeMesh.SetVertices(vertices);
            shadeMesh.SetUVs(0,uv);
            shadeMesh.SetColors(masks);
            shadeMesh.SetTriangles(triangles,0);
            var shadows = new GameObject("Terrain fitted contact shadows");
            shadows.transform.SetParent(visual,false);
            var contactMat = Resources.Load<Material>("SeaAtmosphereV37/ContactKeep");
            AddRenderer(shadows,shadeMesh,contactMat);
        }

        void AddGroundPatch(Vector3 center, float radius, List<Vector3> vertices, List<Vector2> uv,
            List<int> triangles, List<Color32> masks, bool grove = false)
        {
            int first = vertices.Count;
            for (int z = 0; z < Grid; z++)
            for (int x = 0; x < Grid; x++)
            {
                var t = new Vector2(x,z) / (Grid-1);
                float px = center.x + (t.x * 2 - 1) * radius;
                float pz = center.z + (t.y * 2 - 1) * radius;
                float y = grove ? coast.GrassHeightAt(px,pz) : coast.HeightAt(px,pz);
                vertices.Add(new Vector3(px,y + .035f,pz));
                uv.Add(t);
                byte alpha = (byte)Mathf.RoundToInt(Mathf.InverseLerp(SeaLifeRuntime.Sea + .35f,SeaLifeRuntime.Sea + .85f,y) * (grove ? 126 : 180));
                masks.Add(new Color32(255,255,255,alpha));
                if (x == 0 || z == 0) continue;
                int c = first + z * Grid + x;
                triangles.Add(c-Grid-1);
                triangles.Add(c-1);
                triangles.Add(c-Grid);
                triangles.Add(c-Grid);
                triangles.Add(c-1);
                triangles.Add(c);
            }
        }

        static Mesh MakeBeam(float weight = 1f)
        {
            var mesh = new Mesh { name = "V37 Sun Shaft" };
            mesh.vertices = new[] {
                new Vector3(-.50f,-.5f,0), new Vector3(.50f,-.5f,0),
                new Vector3(-.38f,.5f,0), new Vector3(.38f,.5f,0)
            };
            mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one };
            var col = new Color(1f, 1f, 1f, weight);
            mesh.colors = new[] { col, col, col, col };
            mesh.triangles = new[] { 0,2,1, 2,3,1 };
            return mesh;
        }

        static void AddRenderer(GameObject owner, Mesh mesh, Material material, float weight = 1)
        {
            owner.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = owner.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            if (weight < 1)
            {
                var props = new MaterialPropertyBlock();
                props.SetFloat(ShaftWeight,weight);
                renderer.SetPropertyBlock(props);
            }
        }

        void SyncGridTilesV45(bool outdoors, bool ortho)
        {
            bool wantShelf = outdoors && !ortho && shelfSourceRendererV45 != null && v45ShelfTiles != null;
            if (wantShelf != shelfTilesActiveV45)
            {
                shelfTilesActiveV45 = wantShelf;
                if (v45ShelfTiles != null) v45ShelfTiles.gameObject.SetActive(wantShelf);
                if (shelfSourceRendererV45 != null) shelfSourceRendererV45.enabled = !wantShelf;
            }
            if (wantShelf && shelfSourceRendererV45 != null)
            {
                var sm = shelfSourceRendererV45.sharedMaterial;
                for (int i = 0; i < shelfTileRenderersV45.Count; i++)
                {
                    var r = shelfTileRenderersV45[i];
                    if (r != null && r.sharedMaterial != sm) r.sharedMaterial = sm;
                }
            }

            bool harborActive = SeaHarborAndReefUpgradeV27.Active != null && SeaHarborAndReefUpgradeV27.Active.v27AtmosphereEnabled;
            bool wantWater = outdoors && !ortho && harborActive && waterSourceRendererV45 != null && v45WaterTiles != null;
            if (wantWater != waterTilesActiveV45)
            {
                waterTilesActiveV45 = wantWater;
                if (v45WaterTiles != null) v45WaterTiles.gameObject.SetActive(wantWater);
                if (waterSourceRendererV45 != null) waterSourceRendererV45.enabled = !wantWater;
            }
            if (wantWater && waterSourceRendererV45 != null)
            {
                var wm = waterSourceRendererV45.sharedMaterial;
                for (int i = 0; i < waterTileRenderersV45.Count; i++)
                {
                    var tr = waterTileRenderersV45[i];
                    if (tr != null && tr.sharedMaterial != wm) tr.sharedMaterial = wm;
                }
            }
        }

        void RefreshCanopyLodsV45(bool outdoors)
        {
            if (!outdoors)
            {
                SyncGridTilesV45(false, true);
                for (int i = 0; i < canopyLodBindings.Count; i++)
                {
                    var b = canopyLodBindings[i];
                    if (b.filter != null && b.filter.sharedMesh != b.full) b.filter.sharedMesh = b.full;
                }
                for (int i = 0; i < canopyOriginalMeshesV45.Count; i++)
                {
                    var orig = canopyOriginalMeshesV45[i];
                    if (orig.filter != null && orig.filter.sharedMesh != orig.original)
                        orig.filter.sharedMesh = orig.original;
                }
                for (int i = 0; i < distantCabinLodBindingsV45.Count; i++)
                {
                    var b = distantCabinLodBindingsV45[i];
                    if (b.filter != null && b.filter.sharedMesh != b.full) b.filter.sharedMesh = b.full;
                }
                return;
            }
            var cam = game.view;
            bool ortho = cam.orthographic;
            bool buildMode = bay != null && bay.godBuildMode;
            SyncGridTilesV45(true, ortho);
            float orthoSize = cam.orthographicSize;
            float perspZoom = ortho ? 0f : 104f / Mathf.Max(0.2f, Mathf.Abs(cam.projectionMatrix.m11));
            Vector3 camPos = cam.transform.position;
            bool useDistant = ortho ? (buildMode && orthoSize > 30.0f) : perspZoom > 18.0f;
            for (int i = 0; i < canopyLodBindings.Count; i++)
            {
                var b = canopyLodBindings[i];
                if (b.filter == null) continue;
                // Overview cameras still resolve the coral silhouettes on the near shelf.
                bool distant = b.reef ? (ortho ? buildMode && orthoSize > 30f : perspZoom > 31f) : useDistant;
                Mesh target = distant ? b.distant : b.full;
                if (b.filter.sharedMesh != target) b.filter.sharedMesh = target;
            }
            for (int i = 0; i < distantCabinLodBindingsV45.Count; i++)
            {
                var b = distantCabinLodBindingsV45[i];
                if (b.filter == null) continue;
                bool farCabin = ortho ? (buildMode && orthoSize > 30.0f) : (perspZoom > 18.0f && (camPos - b.bounds.center).sqrMagnitude > 50f * 50f);
                Mesh target = farCabin ? b.distant : b.full;
                if (b.filter.sharedMesh != target) b.filter.sharedMesh = target;
            }
        }

        void OnDestroy()
        {
            AtmospherePresentedV45 = false;
            for (int i = 0; i < canopyLodBindings.Count; i++)
            {
                var b = canopyLodBindings[i];
                if (b.filter != null) b.filter.sharedMesh = b.full;
            }
            for (int i = 0; i < canopyOriginalMeshesV45.Count; i++)
            {
                var orig = canopyOriginalMeshesV45[i];
                if (orig.filter != null) orig.filter.sharedMesh = orig.original;
            }
            for (int i = 0; i < distantCabinLodBindingsV45.Count; i++)
            {
                var b = distantCabinLodBindingsV45[i];
                if (b.filter != null) b.filter.sharedMesh = b.full;
            }
            if (renderingBudgetActive)
            {
                RenderPipelineManager.beginContextRendering -= ApplyRenderingBudget;
                RestorePipelineBudget();
                QualitySettings.vSyncCount = priorVSyncCount;
                Application.targetFrameRate = priorTargetFrameRate;
                QualitySettings.lodBias = priorLodBias;
                QualitySettings.anisotropicFiltering = priorAnisotropicFiltering;
            }
            foreach (var r in batchedSourceRenderers)
                if (r != null) r.enabled = true;
            foreach (var cr in v311CoralRenderersV45)
                if (cr.renderer != null) cr.renderer.enabled = true;
            if (v45StaticBatches != null) Destroy(v45StaticBatches.gameObject);
            if (v45CoralV311Batches != null) Destroy(v45CoralV311Batches.gameObject);
            if (v45ShadowProxies != null) Destroy(v45ShadowProxies.gameObject);
            if (shelfSourceRendererV45 != null) shelfSourceRendererV45.enabled = true;
            if (waterSourceRendererV45 != null) waterSourceRendererV45.enabled = true;
            if (v45ShelfTiles != null) Destroy(v45ShelfTiles.gameObject);
            if (v45WaterTiles != null) Destroy(v45WaterTiles.gameObject);
            if (v45BoatShadowProxy != null) Destroy(v45BoatShadowProxy.gameObject);
            SetDistantCasterBudget(false);
            Shader.SetGlobalVector(Coast,Vector4.zero);
            Shader.SetGlobalVector(CoastWalkerIdV45,Vector4.zero);
            RefreshV40Presentation(false);
            foreach (var caster in newCasters)
                if (caster != null) caster.shadowCastingMode = ShadowCastingMode.Off;
            if (visual != null) Destroy(visual.gameObject);
            if (volume != null) Destroy(volume.gameObject);
            Destroy(profile);
            Destroy(beamMaterial);
            SetTidePoolPresentation(false);
            Destroy(tidePoolMesh);
            Destroy(beamMesh);
            Destroy(shadeMesh);
            if (bowCraft != null) Destroy(bowCraft.gameObject);
            if (inlandScenery != null) Destroy(inlandScenery.gameObject);
            foreach (var asset in v40Assets) Destroy(asset);
        }
    }
}
