using System.Collections.Generic;
using UnityEngine;
using IndusBuilder.Core;
using IndusBuilder.Inventory;
using IndusBuilder.VoxelWorld;
using IndusBuilder.World;

namespace IndusBuilder.Building
{
    public static class StructuralSupportChecker
    {
        public static void CheckAround(VoxelWorldManager world, Vector3 center, float radius)
        {
            if (world == null) return;
            var cols = Physics.OverlapSphere(center, radius + 1.4f);
            var checkedTrees = new HashSet<HarvestableTree>();
            var checkedNodes = new HashSet<HarvestableResourceNode>();
            var checkedPieces = new HashSet<ClayBuildPiece>();
            var checkedFrames = new HashSet<StickFramePiece>();
            var checkedMolds = new HashSet<ClayMoldStation>();
            var checkedStations = new HashSet<CampStationPiece>();
            for (int i = 0; i < cols.Length; i++)
            {
                var c = cols[i];
                if (c == null) continue;
                var tree = c.GetComponentInParent<HarvestableTree>();
                if (tree != null && !tree.IsFalling && !tree.IsFallenTrunk && checkedTrees.Add(tree))
                {
                    Vector3 bp = tree.transform.position;
                    if (world.HasLoadedChunkAt(bp.x, bp.y, bp.z))
                    {
                        float d1 = world.SampleDensity(bp + Vector3.up * 0.1f);
                        float d2 = world.SampleDensity(bp - Vector3.up * 0.28f);
                        if (d1 <= 0f && d2 <= 0f)
                        {
                            tree.TakeChopDamage(9999f, bp + Vector3.up * 0.8f, Vector3.forward);
                        }
                    }
                }
                var node = c.GetComponentInParent<HarvestableResourceNode>();
                if (node != null && checkedNodes.Add(node))
                {
                    Vector3 bp = node.transform.position;
                    if (world.HasLoadedChunkAt(bp.x, bp.y, bp.z) && world.SampleDensity(bp - Vector3.up * 0.22f) <= 0f && world.SampleDensity(bp + Vector3.up * 0.06f) <= 0f)
                    {
                        node.ForceCollapse();
                    }
                }
                var piece = c.GetComponentInParent<ClayBuildPiece>();
                if (piece != null && !piece.HasCollapsed && checkedPieces.Add(piece))
                {
                    piece.RecalculateStability(true);
                }
                var frame = c.GetComponentInParent<StickFramePiece>();
                if (frame != null && checkedFrames.Add(frame))
                {
                    Vector3 pL = frame.transform.position - frame.transform.right * 0.35f - Vector3.up * 0.22f;
                    Vector3 pR = frame.transform.position + frame.transform.right * 0.35f - Vector3.up * 0.22f;
                    if (!HasVoxelOrSolidSupport(world, pL, frame.transform) && !HasVoxelOrSolidSupport(world, pR, frame.transform))
                    {
                        WorldPickupItem.SpawnDrop(ItemType.Stick, 2, frame.transform.position + Vector3.up * 0.35f, Random.insideUnitSphere * 0.6f + Vector3.up * 1.1f);
                        if (frame.ClayFillSteps > 0)
                        {
                            WorldPickupItem.SpawnDrop(ItemType.RawClay, frame.ClayFillSteps, frame.transform.position + Vector3.up * 0.45f, Random.insideUnitSphere * 0.7f + Vector3.up * 1.0f);
                        }
                        var tut = Object.FindAnyObjectByType<TutorialManager>();
                        if (tut != null) tut.ShowToast("Каркас обрушился — подкопана опора", true);
                        Object.Destroy(frame.gameObject);
                    }
                }
                var mold = c.GetComponentInParent<ClayMoldStation>();
                if (mold != null && checkedMolds.Add(mold))
                {
                    if (!HasVoxelOrSolidSupport(world, mold.transform.position - Vector3.up * 0.16f, mold.transform))
                    {
                        ItemType mt = mold.Kind == MoldKind.BrickMold ? ItemType.ClayMoldBrick : ItemType.ClayMoldBlock;
                        WorldPickupItem.SpawnDrop(mt, 1, mold.transform.position + Vector3.up * 0.25f, Vector3.up * 1.0f);
                        Object.Destroy(mold.gameObject);
                    }
                }
                var st = c.GetComponentInParent<CampStationPiece>();
                if (st != null && checkedStations.Add(st))
                {
                    if (!HasVoxelOrSolidSupport(world, st.transform.position - Vector3.up * 0.18f, st.transform))
                    {
                        st.CollapseUndermined();
                    }
                }
            }
        }
        private static bool HasVoxelOrSolidSupport(VoxelWorldManager world, Vector3 checkPos, Transform self)
        {
            if (world.HasLoadedChunkAt(checkPos.x, checkPos.y, checkPos.z) && world.SampleDensity(checkPos) > 0f) return true;
            var hits = Physics.RaycastAll(checkPos + Vector3.up * 0.30f, Vector3.down, 0.55f);
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].collider == null) continue;
                if (hits[i].collider.transform.IsChildOf(self)) continue;
                if (hits[i].collider.GetComponentInParent<WorldPickupItem>() != null) continue;
                if (hits[i].collider.GetComponentInParent<VoxelChunk>() != null) return true;
                if (hits[i].collider.GetComponentInParent<ClayBuildPiece>() != null) return true;
                if (hits[i].collider.GetComponentInParent<StickFramePiece>() != null) return true;
                if (hits[i].collider.GetComponentInParent<FrameBeam>() != null) return true;
            }
            return false;
        }
    }
}
