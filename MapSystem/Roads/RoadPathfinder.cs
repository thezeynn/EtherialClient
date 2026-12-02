using System;
using System.Collections.Generic;
using AtelierClothingClient.MapSystem.Core;
using UnityEngine;

namespace AtelierClothingClient.MapSystem.Roads
{
    public enum TurnDirection
    {
        None = 0,
        Straight = 1,
        SlightRight = 2,
        Right = 3,
        SlightLeft = 4,
        Left = 5,
        UTurn = 6,
        Arrive = 7
    }

    public class RoadPathfinder
    {
        private readonly RoadGraphBuilder _graph;

        private int _capacity;
        private int _runId = 1;
        private float[] _g;
        private float[] _f;
        private int[] _cameFrom;
        private int[] _gStamp;
        private int[] _openStamp;
        private int[] _closedStamp;
        private int[] _heap;
        private int[] _heapPos;
        private int _heapCount;

        public RoadPathfinder(RoadGraphBuilder graph)
        {
            _graph = graph;
        }

        private void EnsureBuffers(int nCount)
        {
            if (_capacity >= nCount) return;
            _capacity = Mathf.Max(nCount + 64, 512);
            _g = new float[_capacity];
            _f = new float[_capacity];
            _cameFrom = new int[_capacity];
            _gStamp = new int[_capacity];
            _openStamp = new int[_capacity];
            _closedStamp = new int[_capacity];
            _heap = new int[_capacity];
            _heapPos = new int[_capacity];
        }

        private void HeapSiftUp(int idx)
        {
            int node = _heap[idx];
            float f = _f[node];
            while (idx > 0)
            {
                int parentIdx = (idx - 1) >> 1;
                int parentNode = _heap[parentIdx];
                if (f >= _f[parentNode]) break;
                _heap[idx] = parentNode;
                _heapPos[parentNode] = idx;
                idx = parentIdx;
            }
            _heap[idx] = node;
            _heapPos[node] = idx;
        }

        private void HeapSiftDown(int idx)
        {
            int node = _heap[idx];
            float f = _f[node];
            int half = _heapCount >> 1;
            while (idx < half)
            {
                int left = (idx << 1) + 1;
                int right = left + 1;
                int bestChild = (right < _heapCount && _f[_heap[right]] < _f[_heap[left]]) ? right : left;
                int childNode = _heap[bestChild];
                if (f <= _f[childNode]) break;
                _heap[idx] = childNode;
                _heapPos[childNode] = idx;
                idx = bestChild;
            }
            _heap[idx] = node;
            _heapPos[node] = idx;
        }

        private void HeapPushOrUpdate(int node)
        {
            if (_openStamp[node] == _runId && _heapPos[node] >= 0)
            {
                HeapSiftUp(_heapPos[node]);
            }
            else
            {
                _openStamp[node] = _runId;
                int idx = _heapCount++;
                _heap[idx] = node;
                _heapPos[node] = idx;
                HeapSiftUp(idx);
            }
        }

        private int HeapPop()
        {
            int top = _heap[0];
            _heapPos[top] = -1;
            _heapCount--;
            if (_heapCount > 0)
            {
                int last = _heap[_heapCount];
                _heap[0] = last;
                _heapPos[last] = 0;
                HeapSiftDown(0);
            }
            return top;
        }

        public List<Vector2> BuildStrictRoadRoute(Vector2 startXZ, Vector2 endXZ, out float totalRouteMeters, out bool endedAtRoadEdge)
        {
            endedAtRoadEdge = false;

            if (!_graph.IsBuilt || _graph.Nodes.Count == 0 || _graph.Edges.Count == 0)
            {
                totalRouteMeters = Vector2.Distance(startXZ, endXZ);
                return new List<Vector2> { startXZ, endXZ };
            }

            const float searchLimit = 850f;
            if (!_graph.TryFindNearestRoadProjection(startXZ, searchLimit, true, out int startEdgeId, out int su, out Vector2 startProj, out int sv) ||
                !_graph.TryFindNearestRoadProjection(endXZ, searchLimit, true, out int endEdgeId, out int eu, out Vector2 endProj, out int ev))
            {
                totalRouteMeters = Vector2.Distance(startXZ, endXZ);
                return new List<Vector2> { startXZ, endXZ };
            }

            float startOffRoadDist = Vector2.Distance(startXZ, startProj);
            float endOffRoadDist = Vector2.Distance(endXZ, endProj);
            if (endOffRoadDist > 22f) endedAtRoadEdge = true;

            if (startEdgeId == endEdgeId)
            {
                totalRouteMeters = Vector2.Distance(startProj, endProj) + (endedAtRoadEdge ? endOffRoadDist : 0f);
                return new List<Vector2> { startProj, endProj };
            }

            int nCount = _graph.Nodes.Count;
            EnsureBuffers(nCount);

            _runId++;
            if (_runId >= int.MaxValue - 2)
            {
                Array.Clear(_gStamp, 0, _gStamp.Length);
                Array.Clear(_openStamp, 0, _openStamp.Length);
                Array.Clear(_closedStamp, 0, _closedStamp.Length);
                _runId = 1;
            }
            _heapCount = 0;

            _g[su] = Vector2.Distance(startProj, _graph.Nodes[su].Pos);
            _f[su] = _g[su] + Vector2.Distance(_graph.Nodes[su].Pos, endProj);
            _gStamp[su] = _runId;
            _cameFrom[su] = -1;
            HeapPushOrUpdate(su);

            if (sv != su)
            {
                _g[sv] = Vector2.Distance(startProj, _graph.Nodes[sv].Pos);
                _f[sv] = _g[sv] + Vector2.Distance(_graph.Nodes[sv].Pos, endProj);
                _gStamp[sv] = _runId;
                _cameFrom[sv] = -1;
                HeapPushOrUpdate(sv);
            }

            int bestGoalNode = -1;
            float bestGoalCost = float.MaxValue;

            while (_heapCount > 0)
            {
                if (bestGoalNode >= 0 && _f[_heap[0]] >= bestGoalCost) break;
                int current = HeapPop();
                _closedStamp[current] = _runId;

                if (current == eu || current == ev)
                {
                    float totalToProj = _g[current] + Vector2.Distance(_graph.Nodes[current].Pos, endProj);
                    if (totalToProj < bestGoalCost) { bestGoalCost = totalToProj; bestGoalNode = current; }
                }

                RoadNode curNode = _graph.Nodes[current];
                float curG = _g[current];
                for (int e = 0; e < curNode.Edges.Count; e++)
                {
                    RoadEdge edge = curNode.Edges[e];
                    int nb = edge.TargetId;
                    if (_closedStamp[nb] == _runId) continue;

                    float tentativeG = curG + edge.Cost;
                    float prevNbG = (_gStamp[nb] == _runId) ? _g[nb] : float.MaxValue;
                    if (tentativeG < prevNbG)
                    {
                        _g[nb] = tentativeG;
                        _gStamp[nb] = _runId;
                        _cameFrom[nb] = current;
                        _f[nb] = tentativeG + Vector2.Distance(_graph.Nodes[nb].Pos, endProj);
                        HeapPushOrUpdate(nb);
                    }
                }
            }

            int finalRoadNode = bestGoalNode;
            bool unreachableEndEdge = false;
            if (finalRoadNode < 0)
            {
                unreachableEndEdge = true;
                endedAtRoadEdge = true;
                float bestReachDist = float.MaxValue;
                for (int i = 0; i < nCount; i++)
                {
                    if (_gStamp[i] != _runId) continue;
                    float d = (_graph.Nodes[i].Pos - endXZ).sqrMagnitude;
                    if (d < bestReachDist) { bestReachDist = d; finalRoadNode = i; }
                }
                if (finalRoadNode < 0)
                {
                    totalRouteMeters = Vector2.Distance(startXZ, endXZ);
                    return new List<Vector2> { startXZ, endXZ };
                }
            }

            List<Vector2> roadPoints = new List<Vector2>(64);
            int trace = finalRoadNode, firstReachedNode = finalRoadNode;
            while (trace != -1)
            {
                roadPoints.Add(_graph.Nodes[trace].Pos);
                firstReachedNode = trace;
                trace = _cameFrom[trace];
            }
            roadPoints.Reverse();

            float startEdgeLen = Vector2.Distance(_graph.Nodes[_graph.Edges[startEdgeId].NodeA].Pos, _graph.Nodes[_graph.Edges[startEdgeId].NodeB].Pos);
            if (startOffRoadDist < 30f && Vector2.Distance(startProj, _graph.Nodes[firstReachedNode].Pos) >= Mathf.Max(4f, startEdgeLen * 0.45f))
                roadPoints.Insert(0, startProj);

            if (!unreachableEndEdge)
            {
                float endEdgeLen = Vector2.Distance(_graph.Nodes[_graph.Edges[endEdgeId].NodeA].Pos, _graph.Nodes[_graph.Edges[endEdgeId].NodeB].Pos);
                if (Vector2.Distance(_graph.Nodes[finalRoadNode].Pos, endProj) >= Mathf.Max(5f, endEdgeLen * 0.45f))
                    roadPoints.Add(endProj);
            }

            totalRouteMeters = 0f;
            for (int i = 1; i < roadPoints.Count; i++) totalRouteMeters += Vector2.Distance(roadPoints[i - 1], roadPoints[i]);
            if (endedAtRoadEdge) totalRouteMeters += endOffRoadDist;
            return roadPoints;
        }

        public void EvaluateRouteGuidance(
            List<Vector2> pts,
            Vector2 gpsTargetPos,
            Vector2 posXZ,
            ref int waypointIdx,
            out float remainingMeters,
            out Vector2 lookaheadTarget,
            out bool needsRecalc)
        {
            needsRecalc = false;
            int count = pts.Count;
            if (count < 2)
            {
                lookaheadTarget = gpsTargetPos;
                remainingMeters = Vector2.Distance(posXZ, gpsTargetPos);
                return;
            }

            int startSeg = Mathf.Clamp(waypointIdx, 0, count - 2);
            int endSeg = Mathf.Min(count - 2, startSeg + 8);
            int bestSeg = startSeg;
            float bestDistSq = float.MaxValue;
            Vector2 bestProj = pts[startSeg];

            for (int i = startSeg; i <= endSeg; i++)
            {
                float sq = RoadGraphBuilder.PointToSegmentDistSq(posXZ, pts[i], pts[i + 1], out Vector2 proj, out _);
                if (sq < bestDistSq) { bestDistSq = sq; bestSeg = i; bestProj = proj; }
            }

            if (bestDistSq > 52f * 52f)
            {
                for (int i = 0; i < count - 1; i++)
                {
                    if (i >= startSeg && i <= endSeg) continue;
                    float sq = RoadGraphBuilder.PointToSegmentDistSq(posXZ, pts[i], pts[i + 1], out Vector2 proj, out _);
                    if (sq < bestDistSq) { bestDistSq = sq; bestSeg = i; bestProj = proj; }
                }
                if (bestDistSq > 55f * 55f) needsRecalc = true;
            }

            waypointIdx = bestSeg;

            remainingMeters = Vector2.Distance(bestProj, pts[bestSeg + 1]);
            for (int k = bestSeg + 1; k < count - 1; k++)
                remainingMeters += Vector2.Distance(pts[k], pts[k + 1]);

            if (Vector2.Distance(pts[count - 1], gpsTargetPos) > 4f)
                remainingMeters += Vector2.Distance(pts[count - 1], gpsTargetPos);

            if (bestSeg >= count - 2 && Vector2.Distance(posXZ, gpsTargetPos) < 42f)
            {
                lookaheadTarget = gpsTargetPos;
                return;
            }

            float lookaheadLeft = 36f;
            Vector2 cur = bestProj;
            lookaheadTarget = pts[count - 1];

            for (int k = bestSeg + 1; k < count; k++)
            {
                Vector2 next = pts[k];
                float segLen = Vector2.Distance(cur, next);
                if (segLen >= lookaheadLeft)
                {
                    lookaheadTarget = Vector2.Lerp(cur, next, lookaheadLeft / Mathf.Max(0.01f, segLen));
                    return;
                }
                lookaheadLeft -= segLen;
                cur = next;
            }

            if (Vector2.Distance(cur, gpsTargetPos) > 2f)
                lookaheadTarget = gpsTargetPos;
        }

        public void EvaluateTurnByTurn(
            List<Vector2> pts,
            Vector2 gpsTargetPos,
            Vector2 posXZ,
            float playerYawDeg,
            int waypointIdx,
            out TurnDirection dir,
            out float distToEventMeters)
        {
            dir = TurnDirection.Straight;
            distToEventMeters = Vector2.Distance(posXZ, gpsTargetPos);

            int count = pts.Count;
            if (count < 2)
            {
                if (distToEventMeters <= 40f) dir = TurnDirection.Arrive;
                return;
            }

            int bestSeg = Mathf.Clamp(waypointIdx, 0, count - 2);
            RoadGraphBuilder.PointToSegmentDistSq(posXZ, pts[bestSeg], pts[bestSeg + 1], out Vector2 bestProj, out _);

            Vector2 segForward = pts[bestSeg + 1] - pts[bestSeg];
            if (segForward.sqrMagnitude < 0.1f && bestSeg + 2 < count)
                segForward = pts[bestSeg + 2] - pts[bestSeg];

            if (segForward.sqrMagnitude > 0.1f)
            {
                float routeAngle = Mathf.Atan2(segForward.x, segForward.y) * Mathf.Rad2Deg;
                if (Mathf.Abs(Mathf.DeltaAngle(playerYawDeg, routeAngle)) > 125f)
                {
                    dir = TurnDirection.UTurn;
                    distToEventMeters = 0f;
                    return;
                }
            }

            // Kayan pencere ile ilk keskin kavşağı (|açı| >= 38°) ara
            float accum = Vector2.Distance(bestProj, pts[bestSeg + 1]);
            for (int k = bestSeg + 1; k < count - 1; k++)
            {
                if (accum > 380f) break;

                Vector2 pBefore = WalkBackward(pts, k, 22f, bestSeg, bestProj);
                Vector2 pAfter = WalkForward(pts, k, 22f);

                Vector2 dIn = pts[k] - pBefore;
                Vector2 dOut = pAfter - pts[k];
                if (dIn.sqrMagnitude > 1f && dOut.sqrMagnitude > 1f)
                {
                    dIn.Normalize();
                    dOut.Normalize();
                    float cross = dIn.x * dOut.y - dIn.y * dOut.x;
                    float dot = Vector2.Dot(dIn, dOut);
                    float angDeg = Mathf.Atan2(cross, dot) * Mathf.Rad2Deg; // (-) Sağ, (+) Sol

                    float absAng = Mathf.Abs(angDeg);
                    if (absAng >= 38f)
                    {
                        distToEventMeters = accum;
                        if (absAng >= 145f) dir = TurnDirection.UTurn;
                        else if (angDeg < 0f) dir = absAng < 60f ? TurnDirection.SlightRight : TurnDirection.Right;
                        else dir = absAng < 60f ? TurnDirection.SlightLeft : TurnDirection.Left;
                        return;
                    }
                }

                accum += Vector2.Distance(pts[k], pts[k + 1]);
            }

            float rem = Vector2.Distance(bestProj, pts[bestSeg + 1]);
            for (int k = bestSeg + 1; k < count - 1; k++)
                rem += Vector2.Distance(pts[k], pts[k + 1]);
            if (Vector2.Distance(pts[count - 1], gpsTargetPos) > 4f)
                rem += Vector2.Distance(pts[count - 1], gpsTargetPos);

            distToEventMeters = rem;
            dir = rem <= 42f ? TurnDirection.Arrive : TurnDirection.Straight;
        }

        private static Vector2 WalkBackward(List<Vector2> pts, int vertexIdx, float distLeft, int minSeg, Vector2 minProj)
        {
            Vector2 cur = pts[vertexIdx];
            for (int i = vertexIdx - 1; i >= minSeg; i--)
            {
                Vector2 prev = (i == minSeg) ? minProj : pts[i];
                float seg = Vector2.Distance(cur, prev);
                if (seg >= distLeft)
                    return Vector2.Lerp(cur, prev, distLeft / Mathf.Max(0.01f, seg));
                distLeft -= seg;
                cur = prev;
            }
            return cur;
        }

        private static Vector2 WalkForward(List<Vector2> pts, int vertexIdx, float distLeft)
        {
            Vector2 cur = pts[vertexIdx];
            for (int i = vertexIdx + 1; i < pts.Count; i++)
            {
                Vector2 next = pts[i];
                float seg = Vector2.Distance(cur, next);
                if (seg >= distLeft)
                    return Vector2.Lerp(cur, next, distLeft / Mathf.Max(0.01f, seg));
                distLeft -= seg;
                cur = next;
            }
            return cur;
        }
    }
}