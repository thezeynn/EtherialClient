using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using AtelierClothingClient.MapSystem.Core;
using SDG.Unturned;
using UnityEngine;

namespace AtelierClothingClient.MapSystem.Roads
{
    public class RoadGraphBuilder
    {
        public const int SpatialGridRes = 32;

        private static readonly string[] RoadObjectBlacklist =
        {
            "sign", "light", "lamp", "fence", "barrier", "barricade", "cone", "barrel",
            "flare", "roadblock", "blockade", "curb", "bollard", "railing", "guardrail",
            "hydrant", "trash", "bin", "bench", "post", "pole", "decal", "prop",
            "tree", "bush", "vehicle", "car", "truck", "yield", "mailbox",
            "traffic", "railroad", "rail", "train", "offroad", "roadside", "crosswalk",
            "wreck", "debris", "rubble", "building", "house", "garage", "shed",
            "shop", "store", "warehouse", "hangar", "bunker", "station", "motel", "diner"
        };

        private static readonly string[] RoadObjectWhitelist =
        {
            "road line", "road_line", "road quad", "road_quad", "road turn", "road_turn",
            "road tri", "road_tri", "road t", "road_t", "road tee", "road_tee",
            "road fork", "road_fork", "road split", "road_split", "road bend", "road_bend",
            "road junction", "road_junction", "road_3", "road 3", "road_4", "road 4",
            "road cap", "road_cap", "road corner", "road curve", "road straight",
            "road cross", "road end", "roadway", "block road", "block_road",
            "roundabout", "intersection", "overpass", "underpass",
            "highway", "avenue", "boulevard", "bridge"
        };

        public readonly List<RoadNode> Nodes = new List<RoadNode>();
        public readonly List<UndirectedEdge> Edges = new List<UndirectedEdge>();
        public bool IsBuilt { get; private set; }
        public float MapSize { get; private set; } = 2048f;

        private IReadOnlyList<string> _customKeywords;
        private List<int>[] _edgeBuckets;
        private List<int>[] _nodeBuckets;
        private int[] _edgeVisitStamp = Array.Empty<int>();
        private int _edgeVisitRunId = 1;

        private bool _physicsRefDone;
        private Type _tCollider;
        private Type _tBoxCollider;
        private Type _tMeshCollider;
        private PropertyInfo _pIsTrigger;
        private PropertyInfo _pBoxSize;
        private PropertyInfo _pBoxCenter;
        private PropertyInfo _pSharedMesh;

        public void Clear()
        {
            Nodes.Clear();
            Edges.Clear();
            _edgeBuckets = null;
            _nodeBuckets = null;
            IsBuilt = false;
        }

        public IEnumerator BuildRoadGraphCoroutine(float mapSize, IReadOnlyList<string> customKeywords = null)
        {
            Clear();
            MapSize = Mathf.Max(512f, mapSize);
            _customKeywords = customKeywords;
            EnsurePhysicsReflection();

            List<int> roadStartIndices = new List<int>();
            List<int> roadCounts = new List<int>();
            List<bool> roadIsLoop = new List<bool>();
            int roadId = 0;

            try
            {
                Type lrType = typeof(LevelRoads);
                PropertyInfo pRoads = lrType.GetProperty("roads", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                FieldInfo fRoads = lrType.GetField("roads", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
                                ?? lrType.GetField("_roads", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);

                IEnumerable roadsEnum = (pRoads != null ? pRoads.GetValue(null, null) : fRoads?.GetValue(null)) as IEnumerable;
                if (roadsEnum != null)
                {
                    foreach (object roadObj in roadsEnum)
                    {
                        if (roadObj == null) continue;
                        List<Vector2> samples = SampleRoadPoints(roadObj);
                        if (samples.Count < 2) continue;

                        int firstId = Nodes.Count;
                        roadStartIndices.Add(firstId);
                        roadCounts.Add(samples.Count);
                        bool isLoop = ReadBoolMember(roadObj, "isLoop");
                        roadIsLoop.Add(isLoop);

                        for (int i = 0; i < samples.Count; i++)
                        {
                            RoadNode node = new RoadNode
                            {
                                Id = Nodes.Count,
                                RoadId = roadId,
                                SeqIndex = i,
                                IsEndpoint = !isLoop && (i == 0 || i == samples.Count - 1),
                                Pos = samples[i]
                            };
                            Nodes.Add(node);
                            if (i > 0)
                                AddGraphEdge(node.Id - 1, node.Id, Vector2.Distance(Nodes[node.Id - 1].Pos, node.Pos));
                        }

                        if (isLoop && samples.Count > 2)
                            AddGraphEdge(firstId, Nodes.Count - 1, Vector2.Distance(Nodes[firstId].Pos, Nodes[Nodes.Count - 1].Pos));

                        roadId++;
                    }
                }
            }
            catch { }

            yield return null;

            try
            {
                LinkIntersectingRoads(roadId, roadStartIndices, roadCounts, roadIsLoop);
                LinkEndpointsToNearbyRoads();
                CompactActiveEdges();
            }
            catch { }

            yield return null;

            try
            {
                int postSplitSplineCount = Nodes.Count;
                BuildObjectRoadGraph(postSplitSplineCount, ref roadId);
                BridgeDisconnectedRoadComponents();
                CollapseStraightDegree2Nodes(85f, 0.996f, 0.85f);
                BuildRoadSpatialGrid();
                IsBuilt = Nodes.Count > 0 && Edges.Count > 0;
            }
            catch { }
        }

        private void LinkIntersectingRoads(int roadId, List<int> roadStartIndices, List<int> roadCounts, List<bool> roadIsLoop)
        {
            List<Vector2> crossingCandidates = new List<Vector2>();
            List<Vector2> linkedSpots = new List<Vector2>();

            for (int r1 = 0; r1 < roadId; r1++)
            {
                int s1 = roadStartIndices[r1], c1 = roadCounts[r1], segCount1 = roadIsLoop[r1] ? c1 : c1 - 1;
                for (int r2 = r1 + 1; r2 < roadId; r2++)
                {
                    int s2 = roadStartIndices[r2], c2 = roadCounts[r2], segCount2 = roadIsLoop[r2] ? c2 : c2 - 1;
                    crossingCandidates.Clear();
                    linkedSpots.Clear();

                    for (int i = 0; i < segCount1; i++)
                    {
                        Vector2 a1 = Nodes[s1 + i].Pos;
                        Vector2 a2 = Nodes[s1 + ((i + 1) % c1)].Pos;

                        for (int j = 0; j < segCount2; j++)
                        {
                            Vector2 b1 = Nodes[s2 + j].Pos;
                            Vector2 b2 = Nodes[s2 + ((j + 1) % c2)].Pos;
                            float distSq = GetClosestJunctionBetweenSegments(a1, a2, b1, b2, out Vector2 midPos);
                            if (distSq <= 12f * 12f) crossingCandidates.Add(midPos);
                        }
                    }

                    for (int c = 0; c < crossingCandidates.Count; c++)
                    {
                        Vector2 mid = crossingCandidates[c];
                        bool tooClose = false;
                        for (int k = 0; k < linkedSpots.Count; k++)
                            if ((linkedSpots[k] - mid).sqrMagnitude < 24f * 24f) { tooClose = true; break; }
                        if (tooClose) continue;

                        int n1 = GetOrSplitNodeOnRoadNear(r1, mid, 15f);
                        int n2 = GetOrSplitNodeOnRoadNear(r2, mid, 15f);
                        if (n1 >= 0 && n2 >= 0 && n1 != n2)
                        {
                            float linkDist = Vector2.Distance(Nodes[n1].Pos, Nodes[n2].Pos);
                            if (linkDist <= 16f && AddGraphEdge(n1, n2, linkDist + 0.5f) >= 0)
                                linkedSpots.Add(mid);
                        }
                    }
                }
            }
        }

        private void LinkEndpointsToNearbyRoads()
        {
            int splineNodeCount = Nodes.Count;
            for (int i = 0; i < splineNodeCount; i++)
            {
                RoadNode ep = Nodes[i];
                if (!ep.IsEndpoint) continue;

                int bestEdge = -1;
                float bestSqr = 28f * 28f;
                Vector2 bestProj = ep.Pos;

                for (int eIdx = 0; eIdx < Edges.Count; eIdx++)
                {
                    UndirectedEdge e = Edges[eIdx];
                    if (e.NodeA < 0 || e.NodeB < 0) continue;
                    if (Nodes[e.NodeA].RoadId == ep.RoadId || Nodes[e.NodeB].RoadId == ep.RoadId) continue;

                    float sqr = PointToSegmentDistSq(ep.Pos, Nodes[e.NodeA].Pos, Nodes[e.NodeB].Pos, out Vector2 proj, out _);
                    if (sqr < bestSqr && !SegmentCrossesWater(ep.Pos, proj))
                    {
                        bestSqr = sqr;
                        bestEdge = eIdx;
                        bestProj = proj;
                    }
                }

                if (bestEdge >= 0)
                {
                    int targetRoad = Nodes[Edges[bestEdge].NodeA].RoadId;
                    int junctionNode = SplitEdgeAtPoint(bestEdge, bestProj, targetRoad);
                    if (junctionNode >= 0) AddGraphEdge(ep.Id, junctionNode, Mathf.Sqrt(bestSqr) + 1.0f);
                }
            }
        }

        private void BuildObjectRoadGraph(int splineNodeCount, ref int nextRoadId)
        {
            Type loType = typeof(LevelObjects);
            PropertyInfo pObjects = loType.GetProperty("objects", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            FieldInfo fObjects = loType.GetField("objects", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
                              ?? loType.GetField("_objects", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            Array gridArr = (pObjects != null ? pObjects.GetValue(null, null) : fObjects?.GetValue(null)) as Array;
            if (gridArr == null || gridArr.Rank != 2) return;

            int objStartIndex = Nodes.Count;
            int len0 = gridArr.GetLength(0), len1 = gridArr.GetLength(1);

            for (int rx = 0; rx < len0; rx++)
            {
                for (int ry = 0; ry < len1; ry++)
                {
                    IEnumerable regionList = gridArr.GetValue(rx, ry) as IEnumerable;
                    if (regionList == null) continue;

                    foreach (object lvlObj in regionList)
                    {
                        if (lvlObj == null) continue;
                        string combinedName = ReadLevelObjectAssetName(lvlObj);
                        if (string.IsNullOrEmpty(combinedName) || !IsRoadObjectName(combinedName, out bool isBridge))
                            continue;

                        Transform tr = ReadTransformMember(lvlObj);
                        Vector3 pos = tr != null ? tr.position : ReadVector3Member(lvlObj, "point");
                        int curObjRoadId = nextRoadId++;
                        List<Vector2> pts = SampleRoadObjectPoints(tr, pos);

                        int prevId = -1;
                        for (int p = 0; p < pts.Count; p++)
                        {
                            RoadNode node = new RoadNode
                            {
                                Id = Nodes.Count,
                                RoadId = curObjRoadId,
                                SeqIndex = p,
                                IsEndpoint = (p == 0 || p == pts.Count - 1),
                                IsObjectRoad = true,
                                IsBridge = isBridge,
                                Pos = pts[p]
                            };
                            Nodes.Add(node);
                            if (prevId >= 0) AddGraphEdge(prevId, node.Id, Vector2.Distance(Nodes[prevId].Pos, node.Pos), isBridge);
                            prevId = node.Id;
                        }
                    }
                }
            }

            if (Nodes.Count == objStartIndex) return;

            const float maxObjDist = 36f;
            float maxObjDistSq = maxObjDist * maxObjDist;
            float maxSplineConnectSq = (maxObjDist + 6f) * (maxObjDist + 6f);
            List<int> nearby = new List<int>(16);

            for (int i = objStartIndex; i < Nodes.Count; i++)
            {
                RoadNode a = Nodes[i];
                nearby.Clear();
                for (int j = objStartIndex; j < Nodes.Count; j++)
                    if (i != j && (a.Pos - Nodes[j].Pos).sqrMagnitude <= maxObjDistSq) nearby.Add(j);

                for (int k = 0; k < nearby.Count; k++)
                {
                    int bId = nearby[k];
                    if (bId <= i) continue;
                    RoadNode b = Nodes[bId];
                    if (a.RoadId == b.RoadId) continue;

                    float dAB2 = (a.Pos - b.Pos).sqrMagnitude;
                    bool blocked = false;
                    for (int m = 0; m < nearby.Count; m++)
                    {
                        int cId = nearby[m];
                        if (cId == bId) continue;
                        Vector2 cPos = Nodes[cId].Pos;
                        if ((a.Pos - cPos).sqrMagnitude < dAB2 * 0.90f && (b.Pos - cPos).sqrMagnitude < dAB2 * 0.90f)
                        { blocked = true; break; }
                    }
                    if (blocked) continue;

                    bool bridgeLink = a.IsBridge || b.IsBridge;
                    if (!bridgeLink && dAB2 > 26f * 26f && SegmentCrossesWater(a.Pos, b.Pos)) continue;
                    AddGraphEdge(a.Id, b.Id, Mathf.Sqrt(dAB2) * 1.02f, bridgeLink);
                }
            }

            for (int s = 0; s < splineNodeCount; s++)
            {
                RoadNode spNode = Nodes[s];
                int bestObj = -1;
                float bestSqr = spNode.IsEndpoint ? maxSplineConnectSq : (24f * 24f);

                for (int o = objStartIndex; o < Nodes.Count; o++)
                {
                    RoadNode objNode = Nodes[o];
                    float sqr = (spNode.Pos - objNode.Pos).sqrMagnitude;
                    if (sqr >= bestSqr) continue;

                    bool hasCloserObj = false;
                    for (int o2 = objStartIndex; o2 < Nodes.Count; o2++)
                    {
                        if (o2 == o) continue;
                        Vector2 cPos = Nodes[o2].Pos;
                        if ((spNode.Pos - cPos).sqrMagnitude < sqr * 0.88f && (objNode.Pos - cPos).sqrMagnitude < sqr * 0.88f)
                        { hasCloserObj = true; break; }
                    }
                    if (hasCloserObj) continue;
                    if (!objNode.IsBridge && sqr > 24f * 24f && SegmentCrossesWater(spNode.Pos, objNode.Pos)) continue;
                    bestSqr = sqr;
                    bestObj = o;
                }

                if (bestObj >= 0) AddGraphEdge(spNode.Id, bestObj, Mathf.Sqrt(bestSqr) * 1.02f, Nodes[bestObj].IsBridge);
            }
        }

        private void BridgeDisconnectedRoadComponents()
        {
            if (Nodes.Count == 0) return;

            for (int iter = 0; iter < 30; iter++)
            {
                for (int i = 0; i < Nodes.Count; i++) Nodes[i].ComponentId = -1;
                int compCount = 0;
                Queue<int> q = new Queue<int>();

                for (int i = 0; i < Nodes.Count; i++)
                {
                    if (Nodes[i].ComponentId != -1) continue;
                    Nodes[i].ComponentId = compCount;
                    q.Enqueue(i);
                    while (q.Count > 0)
                    {
                        int cur = q.Dequeue();
                        foreach (RoadEdge e in Nodes[cur].Edges)
                            if (Nodes[e.TargetId].ComponentId == -1) { Nodes[e.TargetId].ComponentId = compCount; q.Enqueue(e.TargetId); }
                    }
                    compCount++;
                }

                if (compCount <= 1) break;

                int bestA = -1, bestB = -1;
                float bestSqr = 85f * 85f;
                bool isWaterBridge = false;

                for (int i = 0; i < Nodes.Count; i++)
                {
                    RoadNode a = Nodes[i];
                    for (int j = i + 1; j < Nodes.Count; j++)
                    {
                        RoadNode b = Nodes[j];
                        if (a.ComponentId == b.ComponentId) continue;
                        float sqr = (a.Pos - b.Pos).sqrMagnitude;
                        if (sqr < bestSqr && !SegmentCrossesWater(a.Pos, b.Pos)) { bestSqr = sqr; bestA = i; bestB = j; }
                    }
                }

                if (bestA < 0)
                {
                    bestSqr = 220f * 220f;
                    isWaterBridge = true;
                    for (int i = 0; i < Nodes.Count; i++)
                    {
                        RoadNode a = Nodes[i];
                        if (!a.IsEndpoint) continue;
                        for (int j = i + 1; j < Nodes.Count; j++)
                        {
                            RoadNode b = Nodes[j];
                            if (a.ComponentId == b.ComponentId || !b.IsEndpoint) continue;
                            float sqr = (a.Pos - b.Pos).sqrMagnitude;
                            if (sqr < bestSqr) { bestSqr = sqr; bestA = i; bestB = j; }
                        }
                    }
                }

                if (bestA < 0 || bestB < 0) break;
                AddGraphEdge(bestA, bestB, Mathf.Sqrt(bestSqr) * 2.0f + 50f, isWaterBridge);
            }
        }

        private void CollapseStraightDegree2Nodes(float maxCombinedLen, float minCosAngle, float maxChordDev)
        {
            int n = Nodes.Count;
            if (n < 3) return;

            bool[] removed = new bool[n];
            bool[] edgeRemoved = new bool[Edges.Count];
            List<UndirectedEdge> extraEdges = new List<UndirectedEdge>();
            List<float> extraCosts = new List<float>();
            float maxChordDevSq = maxChordDev * maxChordDev;

            for (int u = 0; u < n; u++)
            {
                if (removed[u]) continue;
                RoadNode nodeU = Nodes[u];
                if (nodeU.IsEndpoint || nodeU.Edges.Count != 2) continue;

                RoadEdge e0 = nodeU.Edges[0];
                RoadEdge e1 = nodeU.Edges[1];
                int a = e0.TargetId, b = e1.TargetId;
                if (a == b || removed[a] || removed[b]) continue;

                RoadNode nodeA = Nodes[a], nodeB = Nodes[b];
                if (nodeU.IsBridge != nodeA.IsBridge || nodeU.IsBridge != nodeB.IsBridge) continue;

                bool alreadyConnected = false;
                for (int k = 0; k < nodeA.Edges.Count; k++)
                    if (nodeA.Edges[k].TargetId == b) { alreadyConnected = true; break; }
                if (alreadyConnected) continue;

                Vector2 v1 = nodeU.Pos - nodeA.Pos, v2 = nodeB.Pos - nodeU.Pos;
                float l1 = v1.magnitude, l2 = v2.magnitude;
                if (l1 < 0.1f || l2 < 0.1f || (l1 + l2) > maxCombinedLen) continue;
                if (Vector2.Dot(v1 / l1, v2 / l2) < minCosAngle) continue;
                if (PointToSegmentDistSq(nodeU.Pos, nodeA.Pos, nodeB.Pos, out _, out _) > maxChordDevSq) continue;

                if (e0.EdgeId < edgeRemoved.Length) edgeRemoved[e0.EdgeId] = true;
                if (e1.EdgeId < edgeRemoved.Length) edgeRemoved[e1.EdgeId] = true;

                RemoveEdgeRef(nodeA, u);
                RemoveEdgeRef(nodeB, u);
                removed[u] = true;
                nodeU.Edges.Clear();

                int virtualEdgeId = Edges.Count + extraEdges.Count;
                float newCost = Vector2.Distance(nodeA.Pos, nodeB.Pos);
                extraEdges.Add(new UndirectedEdge { EdgeId = virtualEdgeId, NodeA = a, NodeB = b, IsBridge = nodeU.IsBridge });
                extraCosts.Add(newCost);
                nodeA.Edges.Add(new RoadEdge { TargetId = b, Cost = newCost, EdgeId = virtualEdgeId });
                nodeB.Edges.Add(new RoadEdge { TargetId = a, Cost = newCost, EdgeId = virtualEdgeId });
            }

            int[] oldToNewNode = new int[n];
            List<RoadNode> newNodes = new List<RoadNode>(n);
            for (int i = 0; i < n; i++)
            {
                if (removed[i]) { oldToNewNode[i] = -1; continue; }
                RoadNode rn = Nodes[i];
                oldToNewNode[i] = newNodes.Count;
                rn.Id = newNodes.Count;
                rn.Edges.Clear();
                newNodes.Add(rn);
            }

            List<UndirectedEdge> combinedOldEdges = new List<UndirectedEdge>(Edges.Count + extraEdges.Count);
            List<float> combinedCosts = new List<float>(Edges.Count + extraEdges.Count);

            for (int i = 0; i < Edges.Count; i++)
            {
                if (edgeRemoved[i]) continue;
                UndirectedEdge e = Edges[i];
                if (e.NodeA < 0 || e.NodeB < 0) continue;
                int na = oldToNewNode[e.NodeA], nb = oldToNewNode[e.NodeB];
                if (na < 0 || nb < 0 || na == nb) continue;
                combinedOldEdges.Add(new UndirectedEdge { NodeA = na, NodeB = nb, IsBridge = e.IsBridge });
                combinedCosts.Add(Vector2.Distance(newNodes[na].Pos, newNodes[nb].Pos));
            }

            for (int i = 0; i < extraEdges.Count; i++)
            {
                UndirectedEdge e = extraEdges[i];
                int na = oldToNewNode[e.NodeA], nb = oldToNewNode[e.NodeB];
                if (na < 0 || nb < 0 || na == nb) continue;
                combinedOldEdges.Add(new UndirectedEdge { NodeA = na, NodeB = nb, IsBridge = e.IsBridge });
                combinedCosts.Add(extraCosts[i]);
            }

            Nodes.Clear();
            Nodes.AddRange(newNodes);
            Edges.Clear();

            for (int i = 0; i < combinedOldEdges.Count; i++)
                AddGraphEdge(combinedOldEdges[i].NodeA, combinedOldEdges[i].NodeB, combinedCosts[i], combinedOldEdges[i].IsBridge);
        }

        private void BuildRoadSpatialGrid()
        {
            int totalBuckets = SpatialGridRes * SpatialGridRes;
            _edgeBuckets = new List<int>[totalBuckets];
            _nodeBuckets = new List<int>[totalBuckets];
            for (int i = 0; i < totalBuckets; i++)
            {
                _edgeBuckets[i] = new List<int>(4);
                _nodeBuckets[i] = new List<int>(4);
            }

            float invSize = 1f / MapSize;
            for (int i = 0; i < Nodes.Count; i++)
            {
                Vector2 p = Nodes[i].Pos;
                int cx = Mathf.Clamp(Mathf.FloorToInt(((p.x * invSize) + 0.5f) * SpatialGridRes), 0, SpatialGridRes - 1);
                int cy = Mathf.Clamp(Mathf.FloorToInt(((p.y * invSize) + 0.5f) * SpatialGridRes), 0, SpatialGridRes - 1);
                _nodeBuckets[cy * SpatialGridRes + cx].Add(i);
            }

            for (int i = 0; i < Edges.Count; i++)
            {
                UndirectedEdge e = Edges[i];
                Vector2 a = Nodes[e.NodeA].Pos, b = Nodes[e.NodeB].Pos;
                int x0 = Mathf.Clamp(Mathf.FloorToInt(((Mathf.Min(a.x, b.x) * invSize) + 0.5f) * SpatialGridRes), 0, SpatialGridRes - 1);
                int x1 = Mathf.Clamp(Mathf.FloorToInt(((Mathf.Max(a.x, b.x) * invSize) + 0.5f) * SpatialGridRes), 0, SpatialGridRes - 1);
                int y0 = Mathf.Clamp(Mathf.FloorToInt(((Mathf.Min(a.y, b.y) * invSize) + 0.5f) * SpatialGridRes), 0, SpatialGridRes - 1);
                int y1 = Mathf.Clamp(Mathf.FloorToInt(((Mathf.Max(a.y, b.y) * invSize) + 0.5f) * SpatialGridRes), 0, SpatialGridRes - 1);

                for (int cy = y0; cy <= y1; cy++)
                {
                    int row = cy * SpatialGridRes;
                    for (int cx = x0; cx <= x1; cx++)
                        _edgeBuckets[row + cx].Add(e.EdgeId);
                }
            }

            if (_edgeVisitStamp.Length < Edges.Count)
                _edgeVisitStamp = new int[Mathf.Max(64, Edges.Count)];
        }

        public int FindNearestRoadNode(Vector2 pos, float maxDist)
        {
            if (Nodes.Count == 0) return -1;
            float bestSqr = maxDist * maxDist;
            int bestId = -1;

            if (_nodeBuckets != null)
            {
                float cellSize = MapSize / SpatialGridRes;
                int cx = Mathf.Clamp(Mathf.FloorToInt(((pos.x / MapSize) + 0.5f) * SpatialGridRes), 0, SpatialGridRes - 1);
                int cy = Mathf.Clamp(Mathf.FloorToInt(((pos.y / MapSize) + 0.5f) * SpatialGridRes), 0, SpatialGridRes - 1);
                int r = Mathf.Min(SpatialGridRes - 1, Mathf.CeilToInt(maxDist / cellSize) + 1);
                int x0 = Mathf.Max(0, cx - r), x1 = Mathf.Min(SpatialGridRes - 1, cx + r);
                int y0 = Mathf.Max(0, cy - r), y1 = Mathf.Min(SpatialGridRes - 1, cy + r);

                for (int ny = y0; ny <= y1; ny++)
                {
                    int row = ny * SpatialGridRes;
                    for (int nx = x0; nx <= x1; nx++)
                    {
                        List<int> bucket = _nodeBuckets[row + nx];
                        for (int k = 0; k < bucket.Count; k++)
                        {
                            int nid = bucket[k];
                            float sqr = (Nodes[nid].Pos - pos).sqrMagnitude;
                            if (sqr < bestSqr) { bestSqr = sqr; bestId = nid; }
                        }
                    }
                }
                return bestId;
            }

            for (int i = 0; i < Nodes.Count; i++)
            {
                float sqr = (Nodes[i].Pos - pos).sqrMagnitude;
                if (sqr < bestSqr) { bestSqr = sqr; bestId = i; }
            }
            return bestId;
        }

        public bool TryFindNearestRoadProjection(Vector2 pos, float maxDist, bool preferDryLink, out int outEdgeId, out int nodeA, out Vector2 projPos, out int nodeB)
        {
            if (!FindBestProjectionInBuckets(pos, maxDist, false, out outEdgeId, out nodeA, out projPos, out nodeB, out float bestSqr))
                return false;

            if (preferDryLink && bestSqr >= 22f * 22f && SegmentCrossesWater(pos, projPos))
            {
                if (FindBestProjectionInBuckets(pos, maxDist, true, out int dryEdge, out int dryA, out Vector2 dryProj, out int dryB, out _))
                {
                    outEdgeId = dryEdge; nodeA = dryA; projPos = dryProj; nodeB = dryB;
                }
            }
            return true;
        }

        private bool FindBestProjectionInBuckets(Vector2 pos, float maxDist, bool requireDry, out int outEdgeId, out int nodeA, out Vector2 projPos, out int nodeB, out float outBestSqr)
        {
            outEdgeId = -1; nodeA = -1; nodeB = -1; projPos = pos; outBestSqr = maxDist * maxDist;
            if (Edges.Count == 0) return false;

            if (_edgeBuckets != null)
            {
                if (++_edgeVisitRunId >= int.MaxValue - 2)
                {
                    Array.Clear(_edgeVisitStamp, 0, _edgeVisitStamp.Length);
                    _edgeVisitRunId = 1;
                }

                float cellSize = MapSize / SpatialGridRes;
                int cx = Mathf.Clamp(Mathf.FloorToInt(((pos.x / MapSize) + 0.5f) * SpatialGridRes), 0, SpatialGridRes - 1);
                int cy = Mathf.Clamp(Mathf.FloorToInt(((pos.y / MapSize) + 0.5f) * SpatialGridRes), 0, SpatialGridRes - 1);
                bool inBounds = Mathf.Abs(pos.x) <= MapSize * 0.5f && Mathf.Abs(pos.y) <= MapSize * 0.5f;
                int maxRing = Mathf.Min(SpatialGridRes - 1, Mathf.CeilToInt(maxDist / cellSize) + 2);

                for (int ring = 0; ring <= maxRing; ring++)
                {
                    int x0 = Mathf.Max(0, cx - ring), x1 = Mathf.Min(SpatialGridRes - 1, cx + ring);
                    int y0 = Mathf.Max(0, cy - ring), y1 = Mathf.Min(SpatialGridRes - 1, cy + ring);

                    for (int ny = y0; ny <= y1; ny++)
                    {
                        int row = ny * SpatialGridRes;
                        for (int nx = x0; nx <= x1; nx++)
                        {
                            if (ring > 0 && nx != cx - ring && nx != cx + ring && ny != cy - ring && ny != cy + ring)
                                continue;

                            List<int> bucket = _edgeBuckets[row + nx];
                            for (int k = 0; k < bucket.Count; k++)
                            {
                                int edgeId = bucket[k];
                                if (_edgeVisitStamp[edgeId] == _edgeVisitRunId) continue;
                                _edgeVisitStamp[edgeId] = _edgeVisitRunId;

                                UndirectedEdge e = Edges[edgeId];
                                float sqr = PointToSegmentDistSq(pos, Nodes[e.NodeA].Pos, Nodes[e.NodeB].Pos, out Vector2 closest, out _);
                                if (sqr < outBestSqr)
                                {
                                    if (requireDry && sqr >= 22f * 22f && SegmentCrossesWater(pos, closest)) continue;
                                    outBestSqr = sqr; outEdgeId = e.EdgeId; nodeA = e.NodeA; nodeB = e.NodeB; projPos = closest;
                                }
                            }
                        }
                    }

                    if (ring >= 1 && inBounds && outEdgeId >= 0)
                    {
                        float minNextRingDist = ring * cellSize;
                        if (outBestSqr <= minNextRingDist * minNextRingDist) break;
                    }
                }
                return outEdgeId >= 0;
            }

            for (int i = 0; i < Edges.Count; i++)
            {
                UndirectedEdge e = Edges[i];
                float sqr = PointToSegmentDistSq(pos, Nodes[e.NodeA].Pos, Nodes[e.NodeB].Pos, out Vector2 closest, out _);
                if (sqr < outBestSqr)
                {
                    if (requireDry && sqr >= 22f * 22f && SegmentCrossesWater(pos, closest)) continue;
                    outBestSqr = sqr; outEdgeId = e.EdgeId; nodeA = e.NodeA; nodeB = e.NodeB; projPos = closest;
                }
            }
            return outEdgeId >= 0;
        }

        private bool SegmentCrossesWater(Vector2 a, Vector2 b)
        {
            float dist = Vector2.Distance(a, b);
            int samples = Mathf.Clamp(Mathf.CeilToInt(dist / 22f), 2, 14);
            for (int i = 1; i < samples; i++)
            {
                Vector2 pt = Vector2.Lerp(a, b, i / (float)samples);
                if (MapReflectionHelper.IsWorldPointUnderwater(pt.x, pt.y) && FindNearestRoadNode(pt, 25f) < 0)
                    return true;
            }
            return false;
        }

        private int AddGraphEdge(int idA, int idB, float cost, bool isBridge = false)
        {
            if (idA == idB || idA < 0 || idB < 0 || idA >= Nodes.Count || idB >= Nodes.Count) return -1;
            RoadNode na = Nodes[idA];
            for (int i = 0; i < na.Edges.Count; i++)
                if (na.Edges[i].TargetId == idB) return na.Edges[i].EdgeId;

            int edgeId = Edges.Count;
            Edges.Add(new UndirectedEdge { EdgeId = edgeId, NodeA = idA, NodeB = idB, IsBridge = isBridge });
            na.Edges.Add(new RoadEdge { TargetId = idB, Cost = cost, EdgeId = edgeId });
            Nodes[idB].Edges.Add(new RoadEdge { TargetId = idA, Cost = cost, EdgeId = edgeId });
            return edgeId;
        }

        private int GetOrSplitNodeOnRoadNear(int targetRoadId, Vector2 pos, float maxDist)
        {
            int bestNode = -1;
            float bestNodeSq = 7.0f * 7.0f;
            for (int i = 0; i < Nodes.Count; i++)
            {
                if (Nodes[i].RoadId != targetRoadId) continue;
                float sq = (Nodes[i].Pos - pos).sqrMagnitude;
                if (sq < bestNodeSq) { bestNodeSq = sq; bestNode = i; }
            }
            if (bestNode >= 0) return bestNode;

            int bestEdge = -1;
            float bestEdgeSq = maxDist * maxDist;
            Vector2 bestProj = pos;
            for (int i = 0; i < Edges.Count; i++)
            {
                UndirectedEdge e = Edges[i];
                if (e.NodeA < 0 || e.NodeB < 0) continue;
                if (Nodes[e.NodeA].RoadId != targetRoadId || Nodes[e.NodeB].RoadId != targetRoadId) continue;

                float sq = PointToSegmentDistSq(pos, Nodes[e.NodeA].Pos, Nodes[e.NodeB].Pos, out Vector2 proj, out _);
                if (sq < bestEdgeSq) { bestEdgeSq = sq; bestEdge = i; bestProj = proj; }
            }

            if (bestEdge < 0) return -1;
            return SplitEdgeAtPoint(bestEdge, bestProj, targetRoadId);
        }

        private int SplitEdgeAtPoint(int edgeId, Vector2 splitPos, int assignRoadId)
        {
            UndirectedEdge e = Edges[edgeId];
            int u = e.NodeA, v = e.NodeB;
            if (u < 0 || v < 0) return -1;

            if ((Nodes[u].Pos - splitPos).sqrMagnitude < 6.5f * 6.5f) return u;
            if ((Nodes[v].Pos - splitPos).sqrMagnitude < 6.5f * 6.5f) return v;

            RoadNode w = new RoadNode
            {
                Id = Nodes.Count,
                RoadId = assignRoadId,
                SeqIndex = -1,
                IsEndpoint = false,
                IsBridge = e.IsBridge,
                Pos = splitPos
            };
            Nodes.Add(w);

            RemoveEdgeRef(Nodes[u], v);
            RemoveEdgeRef(Nodes[v], u);
            Edges[edgeId] = new UndirectedEdge { EdgeId = edgeId, NodeA = -1, NodeB = -1, IsBridge = false };

            AddGraphEdge(u, w.Id, Vector2.Distance(Nodes[u].Pos, splitPos), e.IsBridge);
            AddGraphEdge(w.Id, v, Vector2.Distance(splitPos, Nodes[v].Pos), e.IsBridge);
            return w.Id;
        }

        private void CompactActiveEdges()
        {
            List<UndirectedEdge> kept = new List<UndirectedEdge>(Edges.Count);
            List<float> costs = new List<float>(Edges.Count);
            for (int i = 0; i < Nodes.Count; i++) Nodes[i].Edges.Clear();

            for (int i = 0; i < Edges.Count; i++)
            {
                UndirectedEdge e = Edges[i];
                if (e.NodeA < 0 || e.NodeB < 0 || e.NodeA == e.NodeB) continue;
                kept.Add(e);
                costs.Add(Vector2.Distance(Nodes[e.NodeA].Pos, Nodes[e.NodeB].Pos));
            }

            Edges.Clear();
            for (int i = 0; i < kept.Count; i++)
                AddGraphEdge(kept[i].NodeA, kept[i].NodeB, costs[i], kept[i].IsBridge);
        }

        private static void RemoveEdgeRef(RoadNode node, int targetId)
        {
            for (int i = node.Edges.Count - 1; i >= 0; i--)
                if (node.Edges[i].TargetId == targetId) node.Edges.RemoveAt(i);
        }

        public static float PointToSegmentDistSq(Vector2 p, Vector2 a, Vector2 b, out Vector2 closest, out float t)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 0.0001f) { t = 0f; closest = a; return (p - a).sqrMagnitude; }
            t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
            closest = a + ab * t;
            return (p - closest).sqrMagnitude;
        }

        private static float GetClosestJunctionBetweenSegments(Vector2 a1, Vector2 a2, Vector2 b1, Vector2 b2, out Vector2 midPos)
        {
            Vector2 r = a2 - a1, s = b2 - b1;
            float denom = r.x * s.y - r.y * s.x;
            if (Mathf.Abs(denom) > 0.0001f)
            {
                Vector2 ba = b1 - a1;
                float t = (ba.x * s.y - ba.y * s.x) / denom;
                float u = (ba.x * r.y - ba.y * r.x) / denom;
                if (t >= -0.02f && t <= 1.02f && u >= -0.02f && u <= 1.02f)
                {
                    midPos = a1 + r * Mathf.Clamp01(t);
                    return 0f;
                }
            }

            float bestSq = PointToSegmentDistSq(a1, b1, b2, out Vector2 c1, out _);
            midPos = (a1 + c1) * 0.5f;
            float d2 = PointToSegmentDistSq(a2, b1, b2, out Vector2 c2, out _);
            if (d2 < bestSq) { bestSq = d2; midPos = (a2 + c2) * 0.5f; }
            float d3 = PointToSegmentDistSq(b1, a1, a2, out Vector2 c3, out _);
            if (d3 < bestSq) { bestSq = d3; midPos = (b1 + c3) * 0.5f; }
            float d4 = PointToSegmentDistSq(b2, a1, a2, out Vector2 c4, out _);
            if (d4 < bestSq) { bestSq = d4; midPos = (b2 + c4) * 0.5f; }
            return bestSq;
        }

        private List<Vector2> SampleRoadPoints(object roadObj)
        {
            List<Vector2> dense = new List<Vector2>();
            Type roadType = roadObj.GetType();
            List<Vector2> jointVerts = new List<Vector2>();

            PropertyInfo pJoints = roadType.GetProperty("joints", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            FieldInfo fJoints = roadType.GetField("joints", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                             ?? roadType.GetField("_joints", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            IEnumerable jointsEnum = (pJoints != null ? pJoints.GetValue(roadObj, null) : fJoints?.GetValue(roadObj)) as IEnumerable;

            if (jointsEnum != null)
                foreach (object jObj in jointsEnum)
                    if (jObj != null) { Vector3 v = ReadVector3Member(jObj, "vertex"); jointVerts.Add(new Vector2(v.x, v.z)); }

            MethodInfo mGetPosSeg = roadType.GetMethod("getPosition", BindingFlags.Public | BindingFlags.Instance, null, new[] { typeof(int), typeof(float) }, null);
            if (mGetPosSeg != null && jointVerts.Count >= 2)
            {
                bool isLoop = ReadBoolMember(roadObj, "isLoop");
                int segCount = isLoop ? jointVerts.Count : jointVerts.Count - 1;
                for (int idx = 0; idx < segCount; idx++)
                {
                    float segLen = Vector2.Distance(jointVerts[idx], jointVerts[(idx + 1) % jointVerts.Count]);
                    int sub = Mathf.Clamp(Mathf.CeilToInt(segLen / 8f), 5, 50);
                    for (int s = 0; s < sub; s++)
                    {
                        Vector3 p = (Vector3)mGetPosSeg.Invoke(roadObj, new object[] { idx, s / (float)sub });
                        AddSampleIfFar(dense, new Vector2(p.x, p.z), 8f);
                    }
                }
                AddSampleIfFar(dense, isLoop ? jointVerts[0] : jointVerts[jointVerts.Count - 1], 2f);
                return SimplifyRoadCurve(dense);
            }

            float estLen = 0f;
            for (int i = 1; i < jointVerts.Count; i++) estLen += Vector2.Distance(jointVerts[i - 1], jointVerts[i]);

            MethodInfo mGetPosFloat = roadType.GetMethod("getPosition", BindingFlags.Public | BindingFlags.Instance, null, new[] { typeof(float) }, null);
            if (mGetPosFloat != null && estLen > 1f)
            {
                int steps = Mathf.Clamp(Mathf.CeilToInt(estLen / 8f), 8, 420);
                for (int s = 0; s <= steps; s++)
                {
                    Vector3 p = (Vector3)mGetPosFloat.Invoke(roadObj, new object[] { s / (float)steps });
                    AddSampleIfFar(dense, new Vector2(p.x, p.z), 8f);
                }
                return SimplifyRoadCurve(dense);
            }

            for (int i = 0; i < jointVerts.Count; i++)
            {
                if (i == 0) { dense.Add(jointVerts[0]); continue; }
                Vector2 a = jointVerts[i - 1], b = jointVerts[i];
                int sub = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / 9f));
                for (int s = 1; s <= sub; s++) AddSampleIfFar(dense, Vector2.Lerp(a, b, s / (float)sub), 8f);
            }
            return SimplifyRoadCurve(dense);
        }

        private List<Vector2> SimplifyRoadCurve(List<Vector2> pts)
        {
            if (pts.Count <= 2) return pts;
            List<Vector2> result = new List<Vector2> { pts[0] };
            int anchorIdx = 0;

            for (int i = 2; i < pts.Count; i++)
            {
                Vector2 a = pts[anchorIdx], b = pts[i];
                bool mustSplit = (b - a).sqrMagnitude > (36f * 36f);
                if (!mustSplit)
                {
                    for (int k = anchorIdx + 1; k < i; k++)
                        if (PointToSegmentDistSq(pts[k], a, b, out _, out _) > 0.85f * 0.85f) { mustSplit = true; break; }
                }
                if (mustSplit) { result.Add(pts[i - 1]); anchorIdx = i - 1; }
            }

            Vector2 last = pts[pts.Count - 1];
            if ((result[result.Count - 1] - last).sqrMagnitude > 1f) result.Add(last);
            return result;
        }

        private void EnsurePhysicsReflection()
        {
            if (_physicsRefDone) return;
            _physicsRefDone = true;
            _tCollider = MapReflectionHelper.FindType("UnityEngine.Collider");
            _tBoxCollider = MapReflectionHelper.FindType("UnityEngine.BoxCollider");
            _tMeshCollider = MapReflectionHelper.FindType("UnityEngine.MeshCollider");
            if (_tCollider != null) _pIsTrigger = _tCollider.GetProperty("isTrigger", BindingFlags.Public | BindingFlags.Instance);
            if (_tBoxCollider != null)
            {
                _pBoxSize = _tBoxCollider.GetProperty("size", BindingFlags.Public | BindingFlags.Instance);
                _pBoxCenter = _tBoxCollider.GetProperty("center", BindingFlags.Public | BindingFlags.Instance);
            }
            if (_tMeshCollider != null) _pSharedMesh = _tMeshCollider.GetProperty("sharedMesh", BindingFlags.Public | BindingFlags.Instance);
        }

        private List<Vector2> SampleRoadObjectPoints(Transform tr, Vector3 centerPos)
        {
            List<Vector2> pts = new List<Vector2>();
            if (tr == null) { pts.Add(new Vector2(centerPos.x, centerPos.z)); return pts; }

            float maxX = 0f, maxZ = 0f;
            Vector3 geomCenterWorld = centerPos;
            bool hasGeomCenter = false;

            if (_tCollider != null)
            {
                try
                {
                    Component[] comps = tr.GetComponentsInChildren<Component>(true);
                    Vector3 centerAccum = Vector3.zero;
                    int centerCount = 0;

                    for (int i = 0; i < comps.Length; i++)
                    {
                        Component col = comps[i];
                        if (col == null || !_tCollider.IsInstanceOfType(col)) continue;
                        if (_pIsTrigger != null && (bool)_pIsTrigger.GetValue(col, null)) continue;

                        Vector3 sz = Vector3.zero;
                        if (_tBoxCollider != null && _pBoxSize != null && _tBoxCollider.IsInstanceOfType(col))
                        {
                            sz = Vector3.Scale((Vector3)_pBoxSize.GetValue(col, null), col.transform.lossyScale);
                            if (_pBoxCenter != null) { centerAccum += col.transform.TransformPoint((Vector3)_pBoxCenter.GetValue(col, null)); centerCount++; }
                        }
                        else if (_tMeshCollider != null && _pSharedMesh != null && _tMeshCollider.IsInstanceOfType(col))
                        {
                            Mesh m = _pSharedMesh.GetValue(col, null) as Mesh;
                            if (m != null)
                            {
                                sz = Vector3.Scale(m.bounds.size, col.transform.lossyScale);
                                centerAccum += col.transform.TransformPoint(m.bounds.center);
                                centerCount++;
                            }
                        }

                        if (Mathf.Abs(sz.x) > maxX) maxX = Mathf.Abs(sz.x);
                        if (Mathf.Abs(sz.z) > maxZ) maxZ = Mathf.Abs(sz.z);
                    }

                    if (centerCount > 0) { geomCenterWorld = centerAccum / centerCount; hasGeomCenter = true; }
                }
                catch { }
            }

            float longLen = Mathf.Max(maxX, maxZ), shortLen = Mathf.Min(maxX, maxZ);
            if (longLen >= 34f && longLen > shortLen * 1.45f)
            {
                Vector3 localAxis = maxZ >= maxX ? Vector3.forward : Vector3.right;
                int segments = Mathf.Clamp(Mathf.CeilToInt(longLen / 30f), 2, 6);
                float halfSpan = longLen * 0.38f;
                Vector3 baseCenter = hasGeomCenter ? geomCenterWorld : tr.position;
                Vector3 worldAxis = tr.TransformDirection(localAxis).normalized;

                for (int s = 0; s <= segments; s++)
                {
                    Vector3 wp = baseCenter + worldAxis * Mathf.Lerp(-halfSpan, halfSpan, s / (float)segments);
                    pts.Add(new Vector2(wp.x, wp.z));
                }
                return pts;
            }

            Vector3 finalCenter = hasGeomCenter ? geomCenterWorld : centerPos;
            pts.Add(new Vector2(finalCenter.x, finalCenter.z));
            return pts;
        }

        private static string ReadLevelObjectAssetName(object lvlObj)
        {
            try
            {
                Type t = lvlObj.GetType();
                PropertyInfo pAsset = t.GetProperty("asset", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                FieldInfo fAsset = t.GetField("asset", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                                ?? t.GetField("_asset", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                object assetObj = pAsset != null ? pAsset.GetValue(lvlObj, null) : fAsset?.GetValue(lvlObj);
                if (assetObj == null) return null;

                Type at = assetObj.GetType();
                string objName = ReadStringMember(at, assetObj, "objectName");
                string assetName = ReadStringMember(at, assetObj, "name");
                string friendly = ReadStringMember(at, assetObj, "FriendlyName");
                return $"{objName} {assetName} {friendly}".ToLowerInvariant();
            }
            catch { return null; }
        }

        private static string ReadStringMember(Type t, object obj, string memberName)
        {
            PropertyInfo p = t.GetProperty(memberName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (p != null && p.PropertyType == typeof(string)) return (p.GetValue(obj, null) as string) ?? "";
            FieldInfo f = t.GetField(memberName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (f != null && f.FieldType == typeof(string)) return (f.GetValue(obj) as string) ?? "";
            return "";
        }

        private static Transform ReadTransformMember(object obj)
        {
            Type t = obj.GetType();
            PropertyInfo p = t.GetProperty("transform", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (p != null) return p.GetValue(obj, null) as Transform;
            FieldInfo f = t.GetField("transform", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                       ?? t.GetField("_transform", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            return f != null ? f.GetValue(obj) as Transform : null;
        }

        private bool IsRoadObjectName(string lowerName, out bool isBridge)
        {
            isBridge = lowerName.Contains("bridge") || lowerName.Contains("overpass");
            for (int i = 0; i < RoadObjectBlacklist.Length; i++)
                if (lowerName.Contains(RoadObjectBlacklist[i])) return false;

            if (_customKeywords != null)
            {
                for (int i = 0; i < _customKeywords.Count; i++)
                    if (!string.IsNullOrEmpty(_customKeywords[i]) && lowerName.Contains(_customKeywords[i])) return true;
            }

            for (int i = 0; i < RoadObjectWhitelist.Length; i++)
                if (lowerName.Contains(RoadObjectWhitelist[i])) return true;

            return false;
        }

        private static void AddSampleIfFar(List<Vector2> list, Vector2 p, float minDist)
        {
            if (list.Count == 0 || Vector2.Distance(list[list.Count - 1], p) >= minDist) list.Add(p);
        }

        private static bool ReadBoolMember(object obj, string name)
        {
            Type t = obj.GetType();
            PropertyInfo p = t.GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (p != null) return (bool)p.GetValue(obj, null);
            FieldInfo f = t.GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                       ?? t.GetField("_" + name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            return f != null && (bool)f.GetValue(obj);
        }

        private static Vector3 ReadVector3Member(object obj, string name)
        {
            Type t = obj.GetType();
            PropertyInfo p = t.GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (p != null) return (Vector3)p.GetValue(obj, null);
            FieldInfo f = t.GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                       ?? t.GetField("_" + name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            return f != null ? (Vector3)f.GetValue(obj) : Vector3.zero;
        }
    }
}