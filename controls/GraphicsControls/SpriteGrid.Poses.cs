using System;
using System.Collections.Generic;
using System.Linq;
using SMWControlibBackend.Graphics.Frames;
using SMWControlibBackend.Interaction;
using SMWControlibControls.InteractionControls;
using static SMWControlibControls.GraphicsControls.VanillaClippingOverlay;

namespace SMWControlibControls.GraphicsControls
{
    public partial class SpriteGrid
    {
        private Func<Frame[]> projectFrames;
        private InteractionMenu interaction;
        private bool transforming;

        public void ConfigurePoses(Func<Frame[]> frames, InteractionMenu hitboxes)
        {
            projectFrames = frames;
            interaction = hitboxes;
        }

        // Return the pose that failed validation, without committing any part of the edit.
        internal Frame TransformPoses(bool all, int dx, int dy, bool flipX, bool flipY)
        {
            if (moving || selecting || projectFrames == null) return null;
            var frames = projectFrames();
            var current = frames.FirstOrDefault(f => ReferenceEquals(f.Tiles, Tiles));
            if (current == null) return null;
            // Keep the active history even when All Poses was invoked from an empty pose.
            var targets = frames.Where(f => f == current || all &&
                (f.Tiles.Count != 0 || interaction != null && f.HitBoxes.Count != 0)).ToArray();

            // Plan in project pixels. Zoom can change between the edit and undo.
            var changes = new List<Action<bool>>();
            var visited = new HashSet<HitBox>(ReferenceEqualityComparer.Instance);
            bool Plan(int x, int y, int width, int height, Action<int, int, bool> apply)
            {
                int nx = flipX ? 2 * MidX - x - width : x + dx;
                int ny = flipY ? 2 * MidY - y - height : y + dy;
                if (nx < -OriginX || ny < -OriginY || nx + width > 256 - OriginX || ny + height > 240 - OriginY)
                    return false;
                changes.Add(forward => apply(forward ? nx : x, forward ? ny : y, forward));
                return true;
            }

            foreach (var frame in targets)
            {
                foreach (var tile in frame.Tiles)
                {
                    int x = tile.XDisp / tile.Zoom - OriginX, y = tile.YDisp / tile.Zoom - OriginY;
                    var mx = tile.MirroredXOffset;
                    var my = tile.MirroredYOffset;
                    bool fx = tile.FlipX, fy = tile.FlipY;
                    if (!Plan(x, y, tile.Size, tile.Size, (nx, ny, forward) =>
                    {
                        tile.XDisp = (nx + OriginX) * tile.Zoom;
                        tile.YDisp = (ny + OriginY) * tile.Zoom;
                        tile.MirroredXOffset = mx - (nx - x);
                        tile.MirroredYOffset = my - (ny - y);
                        tile.FlipX = fx ^ (forward && flipX);
                        tile.FlipY = fy ^ (forward && flipY);
                    })) return frame;
                }

                if (interaction == null || frame.HitBoxes.Count == 0) continue;
                var boxes = all ? frame.HitBoxes : SeparateBoxes(frame, frames, changes);
                foreach (var box in boxes.OfType<RectangleHitBox>())
                {
                    if (!visited.Add(box)) continue;
                    int x = box.XOffset, y = box.YOffset;
                    var mx = box.MirroredXOffset;
                    var my = box.MirroredYOffset;
                    if (!Plan(x, y, box.Width, box.Height, (nx, ny, _) =>
                    {
                        box.XOffset = nx;
                        box.YOffset = ny;
                        box.MirroredXOffset = mx - (nx - x);
                        box.MirroredYOffset = my - (ny - y);
                    })) return frame;
                }
            }

            if (changes.Count == 0) return null;
            var step = new Snapshot(null, null, null, null, false)
            {
                Participants = targets.Select(f => histories.GetOrCreateValue(f.Tiles)).ToArray(),
                Apply = forward =>
                {
                    transforming = true;
                    try { foreach (var change in changes) change(forward); }
                    finally { transforming = false; }
                    foreach (var frame in targets) frame.IsDirty();
                    ReDraw();
                    buildSelectionBox();
                }
            };
            foreach (var history in step.Participants) Record(history, step);
            step.Apply(true);

            return null;
        }

        private List<HitBox> SeparateBoxes(Frame current, Frame[] frames, List<Action<bool>> changes)
        {
            var original = current.HitBoxes;
            var others = frames.Where(f => f != current).ToArray();
            var shared = new HashSet<HitBox>(others.SelectMany(f => f.HitBoxes), ReferenceEqualityComparer.Instance);
            if (!original.Any(shared.Contains)) return original;

            var copy = original.Select(box => shared.Contains(box) ? box.Clone() : box).ToList();
            var links = others.Where(f => f.ShareWith == current).Append(current)
                .Select(f => (Frame: f, f.ShareWith, f.MustShare)).ToArray();
            var anchor = others.FirstOrDefault(f => ReferenceEquals(f.HitBoxes, original) && f.ShareWith != current)
                ?? others.FirstOrDefault(f => ReferenceEquals(f.HitBoxes, original));
            bool shareAll = interaction.SharingAll;
            changes.Add(forward =>
            {
                current.HitBoxes = forward ? copy : original;
                foreach (var link in links)
                {
                    var frame = link.Frame;
                    frame.ShareWith = forward ? (frame == current || frame == anchor ? null : anchor) : link.ShareWith;
                    frame.MustShare = forward ? frame.ShareWith != null : link.MustShare;
                }
                interaction.SyncSharing(!forward && shareAll, original);
            });
            return copy;
        }
    }
}
