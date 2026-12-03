using Godot;
using Shefu.Runtime;
using System.Threading.Tasks;

namespace Flower
{
    /// <summary>
    /// EntityLogic 共享辅助：射线检测、重叠查询、延时、节点查找。
    /// </summary>
    public static class EntityLogicEx
    {
        /// <summary>
        /// 从屏幕位置发射射线，返回命中的碰撞体（可选过滤层）。
        /// </summary>
        public static Node RaycastFromScreen(Node context, Vector2 screenPos, uint collisionMask)
        {
            Viewport viewport = context.GetViewport();
            Camera3D camera = viewport?.GetCamera3D();
            if (viewport == null || camera == null)
            {
                return null;
            }

            PhysicsDirectSpaceState3D spaceState = camera.GetWorld3D()?.DirectSpaceState;
            if (spaceState == null)
            {
                return null;
            }

            Vector3 origin = camera.ProjectRayOrigin(screenPos);
            Vector3 target = origin + camera.ProjectRayNormal(screenPos) * 1000f;
            PhysicsRayQueryParameters3D query = PhysicsRayQueryParameters3D.Create(origin, target, collisionMask);
            Godot.Collections.Dictionary result = spaceState.IntersectRay(query);
            if (result.Count > 0 && result["collider"].AsGodotObject() is Node collider)
            {
                return collider;
            }

            return null;
        }

        /// <summary>
        /// 从自身位置向下发射射线（用于吸附到地面/放置网格）。
        /// </summary>
        public static bool RaycastDown(Node3D self, float distance, uint collisionMask, out Vector3 hitPosition, out Node hitCollider)
        {
            hitPosition = Vector3.Zero;
            hitCollider = null;

            PhysicsDirectSpaceState3D spaceState = self.GetWorld3D()?.DirectSpaceState;
            if (spaceState == null)
            {
                return false;
            }

            Vector3 origin = self.GlobalPosition;
            Vector3 target = origin + Vector3.Down * distance;
            PhysicsRayQueryParameters3D query = PhysicsRayQueryParameters3D.Create(origin, target, collisionMask);
            Godot.Collections.Dictionary result = spaceState.IntersectRay(query);
            if (result.Count > 0)
            {
                hitPosition = (Vector3)result["position"];
                hitCollider = result["collider"].AsGodotObject() as Node;
                return true;
            }

            return false;
        }

        /// <summary>
        /// 球形重叠查询，返回范围内命中节点。
        /// </summary>
        public static Godot.Collections.Array<Godot.Collections.Dictionary> OverlapSphere(Node3D self, Vector3 center, float radius, uint collisionMask)
        {
            PhysicsDirectSpaceState3D spaceState = self.GetWorld3D()?.DirectSpaceState;
            if (spaceState == null)
            {
                return new Godot.Collections.Array<Godot.Collections.Dictionary>();
            }

            SphereShape3D shape = new SphereShape3D();
            shape.Radius = radius;
            PhysicsShapeQueryParameters3D query = new PhysicsShapeQueryParameters3D();
            query.Shape = shape;
            query.Transform = new Transform3D(Basis.Identity, center);
            query.CollisionMask = collisionMask;
            return spaceState.IntersectShape(query, 64);
        }

        /// <summary>
        /// 在节点树中按组查找第一个节点。
        /// </summary>
        public static T FindInGroup<T>(Node context, string group) where T : class
        {
            SceneTree tree = context.GetTree();
            if (tree == null)
            {
                return null;
            }

            Godot.Collections.Array<Node> nodes = tree.GetNodesInGroup(group);
            if (nodes == null || nodes.Count == 0)
            {
                return null;
            }

            return nodes[0] as T;
        }

        /// <summary>
        /// 沿祖先链查找指定类型节点。
        /// </summary>
        public static T FindInAncestors<T>(Node node) where T : class
        {
            Node current = node;
            while (current != null)
            {
                if (current is T match)
                {
                    return match;
                }

                current = current.GetParent();
            }

            return null;
        }

        /// <summary>
        /// 查找第一个同类型子节点。
        /// </summary>
        public static T FindChildOfType<T>(Node parent, bool recursive = true) where T : class
        {
            foreach (Node child in parent.GetChildren())
            {
                if (child is T match)
                {
                    return match;
                }

                if (recursive)
                {
                    T nested = FindChildOfType<T>(child, true);
                    if (nested != null)
                    {
                        return nested;
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// 延时（秒）。节点离开树后自动取消。
        /// </summary>
        public static async Task Delay(Node node, float seconds)
        {
            if (node == null || !node.IsInsideTree())
            {
                return;
            }

            SceneTree tree = node.GetTree();
            if (tree == null)
            {
                return;
            }

            await node.ToSignal(tree.CreateTimer(Mathf.Max(0f, seconds)), SceneTreeTimer.SignalName.Timeout);
        }

        /// <summary>
        /// 朝向目标的水平旋转（忽略 Y 轴倾角），返回 Euler 弧度，可直接赋给 GlobalRotation。
        /// </summary>
        public static Vector3 LookRotationY(Vector3 from, Vector3 to)
        {
            Vector3 dir = to - from;
            dir.Y = 0f;
            if (dir.LengthSquared() < 0.0001f)
            {
                return Vector3.Zero;
            }

            return new Vector3(0f, Mathf.Atan2(dir.X, dir.Z), 0f);
        }
    }
}
