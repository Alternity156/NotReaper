using System.Collections.Generic;
using UnityEngine;
using NotReaper.Models;

namespace NotReaper.Targets {

	/// <summary>
	/// Chain structure lookups and the Line Chain (behavior 9) curve.
	/// A chain is a head (ChainStart or LineChainStart) followed by the Chain nodes / Chain Sustain of the same hand,
	/// up to the next same-hand target that isn't a chain node. Whether a node belongs to a Line Chain comes from its head.
	/// </summary>
	public static class LineChain {

		/// <summary>Samples per section between two control points, as in game.</summary>
		public const int SamplesPerSection = 10;

		/// <summary>Index of the target in Timeline.orderedNotes, or -1.</summary>
		public static int IndexOf(TargetData data) {
			var notes = Timeline.orderedNotes;
			if (notes == null || data == null) return -1;
			var res = Timeline.BinarySearchOrderedNotes(data.time);
			if (!res.found) return -1;
			for (int i = res.index; i < notes.Count && notes[i].data.time == data.time; ++i) {
				if (notes[i].data.ID == data.ID) return i;
			}
			return -1;
		}

		/// <summary>The head (ChainStart or LineChainStart) of the chain this node belongs to, or null.</summary>
		public static Target GetChainHead(TargetData node) {
			if (node == null || !node.behavior.IsChainNode()) return null;
			int index = IndexOf(node);
			if (index < 0) return null;
			var notes = Timeline.orderedNotes;
			for (int i = index - 1; i >= 0; --i) {
				var data = notes[i].data;
				if (data.handType != node.handType) continue;
				if (data.behavior.IsChainNode()) continue;
				return data.behavior.IsChainStart() ? notes[i] : null;
			}
			return null;
		}

		/// <summary>The chain nodes (Chain / Chain Sustain) that follow a chain head on its hand, in tick order.</summary>
		public static List<Target> GetChainNodes(Target head) {
			var nodes = new List<Target>();
			if (head == null || !head.data.behavior.IsChainStart()) return nodes;
			int index = IndexOf(head.data);
			if (index < 0) return nodes;
			var notes = Timeline.orderedNotes;
			for (int i = index + 1; i < notes.Count; ++i) {
				var data = notes[i].data;
				if (data.handType != head.data.handType) continue;
				if (!data.behavior.IsChainNode()) break;
				nodes.Add(notes[i]);
			}
			return nodes;
		}

		/// <summary>True if this target is a node of a Line Chain (its head is a LineChainStart).</summary>
		public static bool IsLineChainNode(TargetData node) {
			var head = GetChainHead(node);
			return head != null && head.data.behavior == TargetBehavior.LineChainStart;
		}

		/// <summary>
		/// The in-game Line Chain curve: a centripetal Catmull-Rom spline (alpha 0.5) through the control points
		/// (head, then each node in tick order), with mirrored end points, sampled SamplesPerSection times per section.
		/// </summary>
		public static List<Vector2> GetCurve(List<Vector2> controlPoints) {
			var curve = new List<Vector2>();
			int count = controlPoints.Count;
			if (count == 0) return curve;
			if (count == 1) {
				curve.Add(controlPoints[0]);
				return curve;
			}

			var p = new List<Vector2>(count + 2);
			p.Add(controlPoints[0] + (controlPoints[0] - controlPoints[1]));
			p.AddRange(controlPoints);
			p.Add(controlPoints[count - 1] + (controlPoints[count - 1] - controlPoints[count - 2]));

			for (int i = 1; i < p.Count - 2; ++i) {
				for (int s = 0; s < SamplesPerSection; ++s) {
					curve.Add(CentripetalCatmullRom(p[i - 1], p[i], p[i + 1], p[i + 2], s / (float)SamplesPerSection));
				}
			}
			curve.Add(controlPoints[count - 1]);
			return curve;
		}

		/// <summary>Point at u (0..1) on the section p1 -> p2 of a centripetal (alpha 0.5) Catmull-Rom spline.</summary>
		public static Vector2 CentripetalCatmullRom(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float u) {
			const float epsilon = 1e-4f;
			float t0 = 0f;
			float t1 = t0 + Mathf.Max(Mathf.Sqrt(Vector2.Distance(p0, p1)), epsilon);
			float t2 = t1 + Mathf.Max(Mathf.Sqrt(Vector2.Distance(p1, p2)), epsilon);
			float t3 = t2 + Mathf.Max(Mathf.Sqrt(Vector2.Distance(p2, p3)), epsilon);
			float t = Mathf.Lerp(t1, t2, u);

			Vector2 a1 = (t1 - t) / (t1 - t0) * p0 + (t - t0) / (t1 - t0) * p1;
			Vector2 a2 = (t2 - t) / (t2 - t1) * p1 + (t - t1) / (t2 - t1) * p2;
			Vector2 a3 = (t3 - t) / (t3 - t2) * p2 + (t - t2) / (t3 - t2) * p3;
			Vector2 b1 = (t2 - t) / (t2 - t0) * a1 + (t - t0) / (t2 - t0) * a2;
			Vector2 b2 = (t3 - t) / (t3 - t1) * a2 + (t - t1) / (t3 - t1) * a3;
			return (t2 - t) / (t2 - t1) * b1 + (t - t1) / (t2 - t1) * b2;
		}
	}
}
