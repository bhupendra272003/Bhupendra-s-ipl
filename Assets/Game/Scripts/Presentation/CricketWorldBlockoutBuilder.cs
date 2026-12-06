using System.Collections.Generic;
using UnityEngine;
using IPLLegends.Franchise;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Builds an original, lightweight cricket-ground blockout from procedural meshes.
    /// Add to an empty scene object and use the component context menu to build.
    /// Units: one Unity unit represents approximately one metre.
    /// </summary>
    [ExecuteAlways]
    public sealed class CricketWorldBlockoutBuilder : MonoBehaviour
    {
        [Header("Build")]
        [SerializeField] private bool buildOnPlay = false;
        [SerializeField] private bool createLighting = true;
        [SerializeField] private string stadiumId = "chepauk";
        [SerializeField, Min(24)] private int fieldSegments = 96;

        [Header("Ground dimensions (metres)")]
        [SerializeField, Min(40f)] private float fieldRadiusX = 72f;
        [SerializeField, Min(35f)] private float fieldRadiusZ = 60f;
        [SerializeField, Min(2f)] private float boundaryInset = 2.5f;
        [SerializeField, Min(1f)] private float pitchLength = 20.12f;
        [SerializeField, Min(2f)] private float pitchWidth = 3.05f;

        [Header("Stands")]
        [SerializeField, Range(6, 24)] private int standRows = 14;
        [SerializeField, Min(0.5f)] private float rowDepth = 1.35f;
        [SerializeField, Min(0.2f)] private float rowRise = 0.42f;
        [SerializeField, Min(1f)] private float standOffset = 8f;

        private const string GeneratedRootName = "__GeneratedCricketWorld";
        private Transform generatedRoot;

        private void Start()
        {
            if (Application.isPlaying && buildOnPlay && transform.Find(GeneratedRootName) == null)
                BuildWorld();
        }

        [ContextMenu("Build Cricket World Blockout")]
        public void BuildWorld()
        {
            ClearGenerated();
            var root = new GameObject(GeneratedRootName);
            root.transform.SetParent(transform, false);
            generatedRoot = root.transform;

            Material grass = MakeMaterial("Outfield | Deep Natural Green", new Color(0.075f, 0.22f, 0.12f));
            Material pitchMat = MakeMaterial("Pitch | Prepared Earth", new Color(0.56f, 0.43f, 0.29f));
            Material creaseMat = MakeMaterial("Crease | Chalk", new Color(0.91f, 0.88f, 0.76f));
            Material ropeMat = MakeMaterial("Boundary | Rope", new Color(0.93f, 0.78f, 0.32f));
            Material standMat = MakeMaterial("Stands | Concrete", new Color(0.16f, 0.19f, 0.23f));
            StadiumRecord venue = IPLStadiumCatalog.GetById(stadiumId);
            Color accent = GetStadiumSeatAccent(stadiumId);
            Material seatMat = MakeMaterial("Stands | Venue Seat Accent", accent);
            Material roofMat = MakeMaterial("Stadium | Roof Canopy", new Color(0.82f, 0.86f, 0.87f));
            Material pavilionMat = MakeMaterial("Stadium | Pavilion", new Color(0.18f, 0.22f, 0.27f));
            Material stumpMat = MakeMaterial("Wickets | Timber", new Color(0.88f, 0.81f, 0.63f));

            BuildOvalField(grass);
            BuildPitch(pitchMat, creaseMat);
            BuildBoundary(ropeMat);
            BuildStands(standMat, seatMat);
            if (venue != null) BuildVenueArchitecture(venue, roofMat, pavilionMat, seatMat);
            if (venue != null && venue.architecture == StadiumArchitectureStyle.MountainScenicBowl)
                BuildMountainBackdrop();
            BuildWickets(stumpMat);
            BuildPlayerAnchors();

            if (createLighting)
                BuildLighting();

#if UNITY_EDITOR
            if (!Application.isPlaying)
                UnityEditor.SceneView.RepaintAll();
#endif
        }

        [ContextMenu("Clear Generated Cricket World")]
        public void ClearGenerated()
        {
            Transform old = transform.Find(GeneratedRootName);
            if (old == null) return;
            if (Application.isPlaying) Destroy(old.gameObject);
            else DestroyImmediate(old.gameObject);
            generatedRoot = null;
        }

        public void SetStadium(string id)
        {
            stadiumId = id;
            BuildWorld();
        }

        private void BuildVenueArchitecture(StadiumRecord venue, Material roof, Material pavilion, Material accent)
        {
            float halfX = fieldRadiusX + standOffset;
            float halfZ = fieldRadiusZ + standOffset;
            float longX = halfX * 2.15f;
            float longZ = halfZ * 2.15f;
            float roofY = standRows * rowRise + 1.4f;
            float northSouthZ = halfZ + 5f + standRows * rowDepth + 0.7f;
            float eastWestX = halfX + 5f + standRows * rowDepth + 0.7f;

            if (venue.roofStyle != StadiumRoofStyle.Open)
            {
                CreateBoxMesh("North Stand Canopy", generatedRoot, new Vector3(0f, roofY, northSouthZ),
                    new Vector3(longX, 0.55f, 3.0f), roof);
                CreateBoxMesh("South Stand Canopy", generatedRoot, new Vector3(0f, roofY, -northSouthZ),
                    new Vector3(longX, 0.55f, 3.0f), roof);
            }
            if (venue.roofStyle == StadiumRoofStyle.FullRingCanopy ||
                venue.roofStyle == StadiumRoofStyle.DistinctiveCanopy)
            {
                CreateBoxMesh("East Stand Canopy", generatedRoot, new Vector3(eastWestX, roofY, 0f),
                    new Vector3(3.0f, 0.55f, longZ), roof);
                CreateBoxMesh("West Stand Canopy", generatedRoot, new Vector3(-eastWestX, roofY, 0f),
                    new Vector3(3.0f, 0.55f, longZ), roof);
            }
            if (venue.roofStyle == StadiumRoofStyle.DistinctiveCanopy)
            {
                CreateBoxMesh("North Roof Accent", generatedRoot, new Vector3(0f, roofY + 0.34f, northSouthZ - 1.1f),
                    new Vector3(longX * 0.92f, 0.12f, 0.32f), accent);
                CreateBoxMesh("South Roof Accent", generatedRoot, new Vector3(0f, roofY + 0.34f, -northSouthZ + 1.1f),
                    new Vector3(longX * 0.92f, 0.12f, 0.32f), accent);
            }
            if (venue.architecture == StadiumArchitectureStyle.HistoricUrbanOval ||
                venue.architecture == StadiumArchitectureStyle.ClassicGrandOval)
            {
                CreateBoxMesh("Heritage Pavilion", generatedRoot,
                    new Vector3(0f, 5.0f, northSouthZ + 7f), new Vector3(24f, 10f, 7f), pavilion);
            }
            if (venue.architecture == StadiumArchitectureStyle.LargeModernBowl)
            {
                CreateBoxMesh("Main Grand Pavilion", generatedRoot,
                    new Vector3(0f, 6.0f, northSouthZ + 9f), new Vector3(36f, 12f, 9f), pavilion);
            }
            BuildFloodlightTowers();
        }

        private void BuildFloodlightTowers()
        {
            Material tower = MakeMaterial("Stadium | Floodlight Tower", new Color(0.12f, 0.14f, 0.16f));
            float x = fieldRadiusX + standOffset + 28f;
            float z = fieldRadiusZ + standOffset + 28f;
            Vector3[] positions =
            {
                new Vector3(-x, 22f, -z), new Vector3(x, 22f, -z),
                new Vector3(-x, 22f, z), new Vector3(x, 22f, z)
            };
            for (int i = 0; i < positions.Length; i++)
            {
                CreateBoxMesh("Floodlight Tower " + (i + 1), generatedRoot, positions[i],
                    new Vector3(1.2f, 44f, 1.2f), tower);
                CreateBoxMesh("Floodlight Head " + (i + 1), generatedRoot,
                    positions[i] + new Vector3(0f, 22.5f, 0f), new Vector3(5.5f, 0.7f, 2.2f), tower);
            }
        }

        private static Color GetStadiumSeatAccent(string id)
        {
            switch (id)
            {
                case "chepauk": return new Color(0.95f, 0.72f, 0.12f);
                case "arun-jaitley": return new Color(0.13f, 0.36f, 0.78f);
                case "narendra-modi": return new Color(0.91f, 0.39f, 0.12f);
                case "eden-gardens": return new Color(0.25f, 0.55f, 0.48f);
                case "ekana": return new Color(0.78f, 0.16f, 0.25f);
                case "wankhede": return new Color(0.08f, 0.29f, 0.65f);
                case "mullanpur": return new Color(0.78f, 0.12f, 0.18f);
                case "sawai-mansingh": return new Color(0.90f, 0.34f, 0.60f);
                case "chinnaswamy": return new Color(0.78f, 0.12f, 0.14f);
                case "rajiv-gandhi": return new Color(0.16f, 0.38f, 0.70f);
                case "barsapara": return new Color(0.20f, 0.55f, 0.40f);
                case "hpca-dharamshala": return new Color(0.22f, 0.45f, 0.68f);
                case "raipur": return new Color(0.12f, 0.50f, 0.56f);
                default: return new Color(0.28f, 0.34f, 0.39f);
            }
        }

        private void BuildMountainBackdrop()
        {
            Material mountain = MakeMaterial("Venue Scenery | Distant Mountain", new Color(0.20f, 0.29f, 0.39f));
            float[] x = { -fieldRadiusX * 1.25f, -fieldRadiusX * 0.6f, 0f, fieldRadiusX * 0.6f, fieldRadiusX * 1.25f };
            for (int i = 0; i < x.Length - 1; i++)
            {
                float mid = (x[i] + x[i + 1]) * 0.5f;
                float h = 22f + (i % 2) * 9f;
                Vector3[] v = { new Vector3(x[i], 0f, fieldRadiusZ + 85f), new Vector3(mid, h, fieldRadiusZ + 86f), new Vector3(x[i + 1], 0f, fieldRadiusZ + 85f) };
                CreateMeshObject("Mountain Silhouette " + (i + 1), v, new[] { 0, 1, 2 }, mountain, Vector3.zero);
            }
        }

        private static Color GetFranchiseAccent(string id)
        {
            switch (id)
            {
                case "CSK": return new Color(0.95f, 0.72f, 0.12f);
                case "DC": return new Color(0.13f, 0.36f, 0.78f);
                case "GT": return new Color(0.10f, 0.16f, 0.29f);
                case "KKR": return new Color(0.36f, 0.25f, 0.57f);
                case "LSG": return new Color(0.15f, 0.45f, 0.78f);
                case "MI": return new Color(0.08f, 0.29f, 0.65f);
                case "PBKS": return new Color(0.78f, 0.12f, 0.18f);
                case "RR": return new Color(0.90f, 0.34f, 0.60f);
                case "RCB": return new Color(0.78f, 0.12f, 0.14f);
                case "SRH": return new Color(0.92f, 0.34f, 0.08f);
                default: return new Color(0.28f, 0.34f, 0.39f);
            }
        }

        private void BuildOvalField(Material material)
        {
            var vertices = new Vector3[fieldSegments + 1];
            var triangles = new int[fieldSegments * 3];
            vertices[0] = Vector3.zero;
            for (int i = 0; i < fieldSegments; i++)
            {
                float angle = Mathf.PI * 2f * i / fieldSegments;
                vertices[i + 1] = new Vector3(Mathf.Cos(angle) * fieldRadiusX, 0f,
                    Mathf.Sin(angle) * fieldRadiusZ);
                int t = i * 3;
                triangles[t] = 0;
                triangles[t + 1] = (i + 1) % fieldSegments + 1;
                triangles[t + 2] = i + 1;
            }
            CreateMeshObject("Oval Outfield", vertices, triangles, material, Vector3.zero);
        }

        private void BuildPitch(Material pitchMaterial, Material creaseMaterial)
        {
            CreateQuad("Central Prepared Pitch", pitchMaterial,
                new Vector3(-pitchWidth * 0.5f, 0.025f, -pitchLength * 0.5f),
                new Vector3(pitchWidth * 0.5f, 0.025f, -pitchLength * 0.5f),
                new Vector3(pitchWidth * 0.5f, 0.025f, pitchLength * 0.5f),
                new Vector3(-pitchWidth * 0.5f, 0.025f, pitchLength * 0.5f));

            float creaseHalfWidth = pitchWidth * 1.9f;
            float[] creaseZ = { -pitchLength * 0.5f, pitchLength * 0.5f };
            for (int i = 0; i < creaseZ.Length; i++)
            {
                float z = creaseZ[i];
                CreateQuad("Popping Crease " + (i + 1), creaseMaterial,
                    new Vector3(-creaseHalfWidth, 0.04f, z - 0.055f),
                    new Vector3(creaseHalfWidth, 0.04f, z - 0.055f),
                    new Vector3(creaseHalfWidth, 0.04f, z + 0.055f),
                    new Vector3(-creaseHalfWidth, 0.04f, z + 0.055f));
            }
        }

        private void BuildBoundary(Material material)
        {
            var go = new GameObject("Boundary Rope");
            go.transform.SetParent(generatedRoot, false);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = true;
            line.positionCount = fieldSegments;
            line.startWidth = 0.24f;
            line.endWidth = 0.24f;
            line.sharedMaterial = material;
            line.numCornerVertices = 3;
            line.numCapVertices = 3;
            for (int i = 0; i < fieldSegments; i++)
            {
                float a = Mathf.PI * 2f * i / fieldSegments;
                line.SetPosition(i, new Vector3(
                    Mathf.Cos(a) * (fieldRadiusX - boundaryInset), 0.12f,
                    Mathf.Sin(a) * (fieldRadiusZ - boundaryInset)));
            }
        }

        private void BuildStands(Material concrete, Material seats)
        {
            float halfX = fieldRadiusX + standOffset;
            float halfZ = fieldRadiusZ + standOffset;
            float longX = halfX * 2.15f;
            float longZ = halfZ * 2.15f;

            BuildStand("North Stand", new Vector3(0f, 0f, halfZ + 5f), longX, 1f, concrete, seats);
            BuildStand("South Stand", new Vector3(0f, 0f, -halfZ - 5f), longX, -1f, concrete, seats);
            BuildSideStand("East Stand", new Vector3(halfX + 5f, 0f, 0f), longZ, 1f, concrete, seats);
            BuildSideStand("West Stand", new Vector3(-halfX - 5f, 0f, 0f), longZ, -1f, concrete, seats);
        }

        private void BuildStand(string label, Vector3 origin, float length, float direction, Material concrete, Material seats)
        {
            var stand = new GameObject(label);
            stand.transform.SetParent(generatedRoot, false);
            for (int row = 0; row < standRows; row++)
            {
                float z = origin.z + direction * (row * rowDepth + rowDepth * 0.5f);
                float y = row * rowRise + rowRise * 0.5f;
                CreateBoxMesh(label + " Tier " + (row + 1), stand.transform,
                    new Vector3(0f, y, z), new Vector3(length, rowRise, rowDepth), row % 3 == 0 ? seats : concrete);
            }
        }

        private void BuildSideStand(string label, Vector3 origin, float length, float direction, Material concrete, Material seats)
        {
            var stand = new GameObject(label);
            stand.transform.SetParent(generatedRoot, false);
            for (int row = 0; row < standRows; row++)
            {
                float x = origin.x + direction * (row * rowDepth + rowDepth * 0.5f);
                float y = row * rowRise + rowRise * 0.5f;
                CreateBoxMesh(label + " Tier " + (row + 1), stand.transform,
                    new Vector3(x, y, 0f), new Vector3(rowDepth, rowRise, length), row % 3 == 0 ? seats : concrete);
            }
        }

        private void BuildWickets(Material material)
        {
            CreateWicket("Striker Wickets", -pitchLength * 0.5f, material);
            CreateWicket("Bowler End Wickets", pitchLength * 0.5f, material);
        }

        private void CreateWicket(string label, float z, Material material)
        {
            var root = new GameObject(label);
            root.transform.SetParent(generatedRoot, false);
            for (int i = -1; i <= 1; i++)
            {
                var stump = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                stump.name = "Stump";
                stump.transform.SetParent(root.transform, false);
                stump.transform.localPosition = new Vector3(i * 0.12f, 0.36f, z);
                stump.transform.localScale = new Vector3(0.035f, 0.36f, 0.035f);
                stump.GetComponent<Renderer>().sharedMaterial = material;
                Collider collider = stump.GetComponent<Collider>();
                if (collider != null) RemoveCollider(collider);
            }
        }

        private void BuildPlayerAnchors()
        {
            CreateAnchor("Striker Anchor", new Vector3(0f, 0f, -pitchLength * 0.5f - 1.8f));
            CreateAnchor("Non Striker Anchor", new Vector3(0f, 0f, pitchLength * 0.5f + 1.8f));
            CreateAnchor("Bowler Run Up Anchor", new Vector3(0f, 0f, pitchLength * 0.5f + 18f));
            CreateAnchor("Ball Release Anchor", new Vector3(0f, 1.8f, pitchLength * 0.5f + 0.8f));
            CreateAnchor("Umpire Anchor", new Vector3(0f, 0f, pitchLength * 0.5f + 2.2f));
            CreateAnchor("Camera Broadcast Anchor", new Vector3(0f, 16f, -fieldRadiusZ - 30f));
            CreateAnchor("Camera High Wide Anchor", new Vector3(0f, 48f, -fieldRadiusZ - 12f));

            Vector3[] fielders =
            {
                new Vector3(-18f,0f,-8f), new Vector3(18f,0f,-8f),
                new Vector3(-28f,0f,10f), new Vector3(28f,0f,10f),
                new Vector3(-42f,0f,0f), new Vector3(42f,0f,0f),
                new Vector3(-20f,0f,30f), new Vector3(20f,0f,30f),
                new Vector3(-52f,0f,-25f), new Vector3(52f,0f,-25f),
                new Vector3(0f,0f,fieldRadiusZ - 8f)
            };
            for (int i = 0; i < fielders.Length; i++)
                CreateAnchor("Fielder Anchor " + (i + 1), fielders[i]);
        }

        private void CreateAnchor(string label, Vector3 position)
        {
            var anchor = new GameObject(label);
            anchor.transform.SetParent(generatedRoot, false);
            anchor.transform.localPosition = position;
        }

        private void BuildLighting()
        {
            var lightObject = new GameObject("Stadium Key Light");
            lightObject.transform.SetParent(generatedRoot, false);
            lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.15f;
            light.shadows = LightShadows.Soft;
        }

        private void CreateQuad(string label, Material material, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            CreateMeshObject(label, new[] { a, b, c, d }, new[] { 0, 2, 1, 0, 3, 2 }, material, Vector3.zero);
        }

        private void CreateMeshObject(string label, Vector3[] vertices, int[] triangles, Material material, Vector3 position)
        {
            var go = new GameObject(label);
            go.transform.SetParent(generatedRoot, false);
            go.transform.localPosition = position;
            var mesh = new Mesh { name = label + " Mesh" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
        }

        private void CreateBoxMesh(string label, Transform parent, Vector3 center, Vector3 size, Material material)
        {
            Vector3 h = size * 0.5f;
            Vector3[] v =
            {
                center + new Vector3(-h.x,-h.y,-h.z), center + new Vector3(h.x,-h.y,-h.z),
                center + new Vector3(h.x,h.y,-h.z), center + new Vector3(-h.x,h.y,-h.z),
                center + new Vector3(-h.x,-h.y,h.z), center + new Vector3(h.x,-h.y,h.z),
                center + new Vector3(h.x,h.y,h.z), center + new Vector3(-h.x,h.y,h.z)
            };
            int[] t =
            {
                0,2,1,0,3,2, 4,5,6,4,6,7, 0,1,5,0,5,4,
                2,3,7,2,7,6, 0,4,7,0,7,3, 1,2,6,1,6,5
            };
            var mesh = new Mesh { name = label + " Mesh" };
            mesh.vertices = v; mesh.triangles = t;
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var go = new GameObject(label);
            go.transform.SetParent(parent, false);
            var filter = go.AddComponent<MeshFilter>(); filter.sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>(); renderer.sharedMaterial = material;
        }

        private static Material MakeMaterial(string label, Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var material = new Material(shader) { name = label, color = color };
            return material;
        }

        private static void RemoveCollider(Collider collider)
        {
            if (Application.isPlaying) Destroy(collider);
            else DestroyImmediate(collider);
        }
    }
}
