using System;
using System.Collections.Generic;
using SDG.Unturned;
using UnityEngine;

namespace AtelierClothingClient
{
    public partial class AtelierShopClientController
    {
        private class MarkerParticle
        {
            public Transform Tr;
            public float Phase;
            public float Speed;
            public float Angle;
            public float RadiusFrac;
        }

        private class WorldMarkerVisual
        {
            public GameObject Root;
            public Transform LowerRing;
            public Transform UpperRing;
            public Light GlowLight;
            public Vector3 Position;
            public float Radius;
            public Material RingMat;
            public Material UpperRingMat;
            public Material ParticleMat;
            public readonly List<MarkerParticle> Particles = new List<MarkerParticle>();
        }

        private readonly List<WorldMarkerVisual> worldMarkers = new List<WorldMarkerVisual>();
        private Mesh sharedCubeMesh;

        private void RebuildWorldMarkers()
        {
            DestroyAllWorldMarkers();
            if (clientMarkers.Count == 0) return;

            try
            {
                EnsureMarkerCubeMesh();

                for (int i = 0; i < clientMarkers.Count; i++)
                {
                    ClientMarkerPoint mp = clientMarkers[i];
                    WorldMarkerVisual vis = CreateMarkerVisual(mp.Position, mp.Radius);
                    if (vis != null) worldMarkers.Add(vis);
                }

                string sName = worldMarkers.Count > 0 && worldMarkers[0].RingMat?.shader != null
                    ? worldMarkers[0].RingMat.shader.name
                    : "NULL";
                ModuleEntry.LogDebug($"WorldMarkers olusturuldu: {worldMarkers.Count} adet, shader={sName}");
            }
            catch (Exception ex)
            {
                ModuleEntry.LogDebug("RebuildWorldMarkers HATA: " + ex);
            }
        }

        private void UpdateWorldMarkers(Player localPlayer)
        {
            if (worldMarkers.Count == 0) return;

            if (isSessionActive)
            {
                SetMarkersVisible(false);
                return;
            }

            Vector3 playerPos = localPlayer.transform.position;
            float t = Time.unscaledTime;

            for (int i = 0; i < worldMarkers.Count; i++)
            {
                WorldMarkerVisual m = worldMarkers[i];
                if (m.Root == null) continue;

                float dist = Vector3.Distance(playerPos, m.Position);
                bool shouldShow = dist <= 45f;
                if (m.Root.activeSelf != shouldShow)
                    m.Root.SetActive(shouldShow);

                if (!shouldShow) continue;

                float pulse = 0.5f + 0.5f * Mathf.Sin(t * 3.0f);

                if (m.LowerRing != null)
                {
                    float s = 1f + 0.03f * Mathf.Sin(t * 3.0f);
                    m.LowerRing.localScale = new Vector3(s, 1f, s);
                    m.LowerRing.Rotate(0f, Time.unscaledDeltaTime * 22f, 0f, Space.Self);
                }

                if (m.UpperRing != null)
                {
                    m.UpperRing.localPosition = new Vector3(0f, 0.22f + pulse * 0.28f, 0f);
                    float us = 0.94f - pulse * 0.05f;
                    m.UpperRing.localScale = new Vector3(us, 1f, us);
                    m.UpperRing.Rotate(0f, -Time.unscaledDeltaTime * 30f, 0f, Space.Self);
                }

                if (m.GlowLight != null)
                    m.GlowLight.intensity = 1.6f + pulse * 0.9f;

                if (m.RingMat != null)
                    m.RingMat.SetColor("_EmissionColor", new Color(1.0f, 0.72f, 0.20f) * (1.2f + pulse * 0.8f));

                for (int p = 0; p < m.Particles.Count; p++)
                {
                    MarkerParticle mp = m.Particles[p];
                    if (mp.Tr == null) continue;

                    float life = (t * mp.Speed + mp.Phase) % 1f;
                    float y = Mathf.Lerp(0.08f, 1.85f, life);
                    float ang = mp.Angle + life * 1.2f;
                    float r = m.Radius * mp.RadiusFrac * (1f - life * 0.12f);

                    mp.Tr.localPosition = new Vector3(Mathf.Cos(ang) * r, y, Mathf.Sin(ang) * r);
                    mp.Tr.localRotation = Quaternion.Euler(t * 80f + p * 25f, t * 110f, 45f);

                    float scale = Mathf.Sin(life * Mathf.PI) * 0.11f;
                    mp.Tr.localScale = new Vector3(scale, scale, scale);
                }
            }
        }

        private void SetMarkersVisible(bool visible)
        {
            for (int i = 0; i < worldMarkers.Count; i++)
            {
                if (worldMarkers[i].Root != null && worldMarkers[i].Root.activeSelf != visible)
                    worldMarkers[i].Root.SetActive(visible);
            }
        }

        private Material CreateEmissiveGoldMaterial(Color baseColor, float emissionMult)
        {
            Shader shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Unlit/Color");

            Material mat = new Material(shader);
            mat.color = baseColor;
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", baseColor * emissionMult);
            mat.SetFloat("_Glossiness", 0.2f);
            mat.SetFloat("_Metallic", 0.1f);
            return mat;
        }

        private WorldMarkerVisual CreateMarkerVisual(Vector3 pos, float radius)
        {
            GameObject root = new GameObject("_AtelierGroundMarker");
            UnityEngine.Object.DontDestroyOnLoad(root);
            root.transform.position = pos + new Vector3(0f, 0.08f, 0f);

            Material ringMat = CreateEmissiveGoldMaterial(new Color(0.98f, 0.72f, 0.20f, 1f), 1.6f);
            Material upperMat = CreateEmissiveGoldMaterial(new Color(1.00f, 0.85f, 0.40f, 1f), 1.3f);
            Material partMat = CreateEmissiveGoldMaterial(new Color(1.00f, 0.88f, 0.45f, 1f), 2.0f);

            Transform lowerRing = BuildRing3D(root.transform, "LowerRing", radius, 0.08f, 0.025f, 40, ringMat);
            Transform upperRing = BuildRing3D(root.transform, "UpperRing", radius * 0.92f, 0.045f, 0.02f, 32, upperMat);

            // Zemine gerçek altın ışık yayan nokta ışığı
            GameObject lightGo = new GameObject("MarkerLight");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1.0f, 0.76f, 0.26f);
            light.range = Mathf.Max(3.5f, radius * 2.2f);
            light.intensity = 2.0f;

            var vis = new WorldMarkerVisual
            {
                Root = root,
                LowerRing = lowerRing,
                UpperRing = upperRing,
                GlowLight = light,
                Position = pos,
                Radius = radius,
                RingMat = ringMat,
                UpperRingMat = upperMat,
                ParticleMat = partMat
            };

            for (int i = 0; i < 16; i++)
            {
                GameObject pGo = new GameObject($"P_{i}");
                pGo.transform.SetParent(root.transform, false);
                MeshFilter mf = pGo.AddComponent<MeshFilter>();
                mf.sharedMesh = sharedCubeMesh;
                MeshRenderer mr = pGo.AddComponent<MeshRenderer>();
                mr.sharedMaterial = partMat;

                vis.Particles.Add(new MarkerParticle
                {
                    Tr = pGo.transform,
                    Phase = i / 16f,
                    Speed = 0.34f + (i % 4) * 0.08f,
                    Angle = (i / 16f) * Mathf.PI * 2f,
                    RadiusFrac = (i % 2 == 0) ? 0.90f : 0.62f
                });
            }

            root.SetActive(false);
            return vis;
        }

        private Transform BuildRing3D(Transform parent, string name, float radius, float thickness, float height, int segments, Material mat)
        {
            GameObject ringParent = new GameObject(name);
            ringParent.transform.SetParent(parent, false);

            float segLen = (2f * Mathf.PI * radius / segments) * 1.06f;

            for (int i = 0; i < segments; i++)
            {
                float a = (i / (float)segments) * Mathf.PI * 2f;
                Vector3 pos = new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
                Vector3 tangent = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a));

                GameObject seg = new GameObject($"S_{i}");
                seg.transform.SetParent(ringParent.transform, false);
                seg.transform.localPosition = pos;
                seg.transform.localRotation = Quaternion.LookRotation(tangent);
                seg.transform.localScale = new Vector3(thickness, height, segLen);

                MeshFilter mf = seg.AddComponent<MeshFilter>();
                mf.sharedMesh = sharedCubeMesh;
                MeshRenderer mr = seg.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
            }

            return ringParent.transform;
        }

        private void DestroyAllWorldMarkers()
        {
            for (int i = 0; i < worldMarkers.Count; i++)
            {
                WorldMarkerVisual m = worldMarkers[i];
                if (m.Root != null) UnityEngine.Object.Destroy(m.Root);
                if (m.RingMat != null) UnityEngine.Object.Destroy(m.RingMat);
                if (m.UpperRingMat != null) UnityEngine.Object.Destroy(m.UpperRingMat);
                if (m.ParticleMat != null) UnityEngine.Object.Destroy(m.ParticleMat);
            }
            worldMarkers.Clear();
        }

        private void EnsureMarkerCubeMesh()
        {
            if (sharedCubeMesh != null) return;

            Vector3[] v =
            {
                new Vector3(-0.5f, -0.5f,  0.5f), new Vector3( 0.5f, -0.5f,  0.5f),
                new Vector3( 0.5f,  0.5f,  0.5f), new Vector3(-0.5f,  0.5f,  0.5f),
                new Vector3( 0.5f, -0.5f, -0.5f), new Vector3(-0.5f, -0.5f, -0.5f),
                new Vector3(-0.5f,  0.5f, -0.5f), new Vector3( 0.5f,  0.5f, -0.5f)
            };

            int[] t =
            {
                0, 1, 2, 0, 2, 3,
                4, 5, 6, 4, 6, 7,
                5, 0, 3, 5, 3, 6,
                1, 4, 7, 1, 7, 2,
                3, 2, 7, 3, 7, 6,
                5, 4, 1, 5, 1, 0
            };

            sharedCubeMesh = new Mesh();
            sharedCubeMesh.vertices = v;
            sharedCubeMesh.triangles = t;
            sharedCubeMesh.RecalculateNormals();
        }
    }
}