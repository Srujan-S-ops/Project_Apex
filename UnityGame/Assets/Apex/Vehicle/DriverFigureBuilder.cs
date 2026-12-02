using System.Collections.Generic;
using Apex.Rendering;
using UnityEngine;

namespace Apex.Vehicle
{
    /// <summary>
    /// Procedural racing driver (original characters, helmet on, visor down) for the menu showroom line-up.
    /// Built from tapered lofts in a fixed pose; local space: feet on y = 0, facing +z, ~1.80 m tall.
    /// </summary>
    public static class DriverFigureBuilder
    {
        public enum Pose { ArmsCrossed, HandsOnHips, FistRaised }

        public struct Suit
        {
            public Color Primary, Accent, Helmet, HelmetStripe, Visor;
        }

        private const int Seg = 14;

        public static Transform Build(Transform parent, string name, Suit suit, Pose pose)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);

            var suitMat = MaterialLibrary.Lit(suit.Primary, 0.05f, 0.42f);
            var accentMat = MaterialLibrary.Lit(suit.Accent, 0.1f, 0.5f);
            var darkMat = MaterialLibrary.Lit(new Color(0.03f, 0.03f, 0.035f), 0.05f, 0.35f);
            var helmetMat = MaterialLibrary.Lit(suit.Helmet, 0.35f, 0.92f);
            var stripeMat = MaterialLibrary.Lit(suit.HelmetStripe, 0.4f, 0.92f);
            var visorMat = MaterialLibrary.Lit(suit.Visor, 0.95f, 0.97f);
            var patchMat = MaterialLibrary.Lit(new Color(0.92f, 0.92f, 0.94f), 0.05f, 0.5f);

            var body = new MeshBuilder();
            var accent = new MeshBuilder();
            var dark = new MeshBuilder();

            // ---------------- legs (slightly apart; weight on one leg for the relaxed poses)
            float shift = pose == Pose.ArmsCrossed ? 0f : 0.025f;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 hip = new Vector3(s * 0.1f + shift, 0.95f, 0f);
                Vector3 knee = new Vector3(s * 0.13f + shift * 0.5f, 0.52f, 0.025f);
                Vector3 ankle = new Vector3(s * 0.165f, 0.1f, -0.01f);
                Limb(body, hip, knee, 0.105f, 0.074f);
                Limb(body, knee, ankle, 0.072f, 0.05f);
                body.AddSphere(knee, Vector3.one * 0.074f, Seg);
                // side stripe
                Limb(accent, hip + new Vector3(s * 0.098f, -0.02f, 0f), knee + new Vector3(s * 0.068f, 0f, 0f), 0.014f, 0.012f);
                Limb(accent, knee + new Vector3(s * 0.068f, 0f, 0f), ankle + new Vector3(s * 0.048f, 0.02f, 0f), 0.012f, 0.01f);
                // boots
                dark.AddSphere(ankle + new Vector3(0f, -0.02f, 0.015f), new Vector3(0.065f, 0.07f, 0.08f), Seg);
                dark.AddBox(new Vector3(ankle.x, 0.035f, 0.055f), new Vector3(0.115f, 0.08f, 0.26f));
                dark.AddSphere(new Vector3(ankle.x, 0.04f, 0.17f), new Vector3(0.05f, 0.04f, 0.045f), 10);
            }

            // ---------------- torso (elliptical loft hips → shoulders)
            float[] ty = { 0.88f, 0.98f, 1.1f, 1.22f, 1.34f, 1.43f, 1.49f };
            float[] tw = { 0.17f, 0.18f, 0.16f, 0.175f, 0.2f, 0.2f, 0.12f };   // half width
            float[] td = { 0.11f, 0.12f, 0.11f, 0.12f, 0.125f, 0.11f, 0.08f };  // half depth
            var rings = new List<Vector3[]>();
            for (int i = 0; i < ty.Length; i++)
                rings.Add(Ring(new Vector3(0f, ty[i], i == 3 || i == 4 ? 0.012f : 0f), Vector3.up, Vector3.right, tw[i], td[i]));
            body.AddLoft(rings, true);
            body.AddSphere(new Vector3(0f, 0.9f, 0f), new Vector3(0.17f, 0.09f, 0.11f), Seg);
            // belt, collar, shoulder panels, chest patch
            accent.AddLoft(new List<Vector3[]>
            {
                Ring(new Vector3(0f, 0.985f, 0f), Vector3.up, Vector3.right, 0.183f, 0.123f),
                Ring(new Vector3(0f, 1.035f, 0f), Vector3.up, Vector3.right, 0.178f, 0.118f)
            }, true);
            dark.AddLoft(new List<Vector3[]>
            {
                Ring(new Vector3(0f, 1.48f, 0f), Vector3.up, Vector3.right, 0.1f, 0.085f),
                Ring(new Vector3(0f, 1.56f, 0.005f), Vector3.up, Vector3.right, 0.075f, 0.07f)
            }, true);
            for (int s = -1; s <= 1; s += 2)
                accent.AddSphere(new Vector3(s * 0.2f, 1.42f, 0f), new Vector3(0.075f, 0.05f, 0.09f), Seg);
            var patch = new MeshBuilder();
            patch.AddBox(new Vector3(-0.08f, 1.3f, 0.128f), new Vector3(0.09f, 0.05f, 0.01f));
            patch.AddBox(new Vector3(0f, 1.15f, 0.122f), new Vector3(0.2f, 0.045f, 0.01f));
            patch.Build("Patches", root, patchMat, false);

            // ---------------- arms
            Vector3 shL = new Vector3(-0.21f, 1.42f, 0f), shR = new Vector3(0.21f, 1.42f, 0f);
            Vector3 elL, elR, haL, haR;
            switch (pose)
            {
                case Pose.ArmsCrossed:
                    elL = new Vector3(-0.27f, 1.17f, 0.12f); haL = new Vector3(0.17f, 1.28f, 0.235f);
                    elR = new Vector3(0.27f, 1.16f, 0.14f); haR = new Vector3(-0.17f, 1.22f, 0.27f);
                    break;
                case Pose.HandsOnHips:
                    elL = new Vector3(-0.4f, 1.17f, -0.03f); haL = new Vector3(-0.2f, 1.0f, 0.04f);
                    elR = new Vector3(0.4f, 1.17f, -0.03f); haR = new Vector3(0.2f, 1.0f, 0.04f);
                    break;
                default:
                    elL = new Vector3(-0.25f, 1.15f, 0.02f); haL = new Vector3(-0.26f, 0.9f, 0.06f);
                    elR = new Vector3(0.36f, 1.62f, 0.02f); haR = new Vector3(0.31f, 1.9f, 0.07f);
                    break;
            }
            foreach (var (sh, el, ha) in new[] { (shL, elL, haL), (shR, elR, haR) })
            {
                body.AddSphere(sh, Vector3.one * 0.082f, Seg);
                Limb(body, sh, el, 0.076f, 0.06f);
                body.AddSphere(el, Vector3.one * 0.06f, Seg);
                Vector3 wrist = Vector3.Lerp(el, ha, 0.86f);
                Limb(body, el, wrist, 0.06f, 0.046f);
                Limb(accent, Vector3.Lerp(el, ha, 0.7f), wrist, 0.062f, 0.05f);   // cuff
                dark.AddSphere(ha, new Vector3(0.055f, 0.062f, 0.055f), Seg);        // glove
            }

            // ---------------- head: balaclava neck, helmet, stripe, visor
            dark.AddLoft(new List<Vector3[]>
            {
                Ring(new Vector3(0f, 1.55f, 0.01f), Vector3.up, Vector3.right, 0.055f, 0.055f),
                Ring(new Vector3(0f, 1.62f, 0.015f), Vector3.up, Vector3.right, 0.06f, 0.06f)
            }, true);
            var helmet = new MeshBuilder();
            Vector3 hc = new Vector3(0f, 1.72f, 0.015f);
            helmet.AddSphere(hc, new Vector3(0.142f, 0.15f, 0.162f), 22);
            helmet.AddLoft(new List<Vector3[]>   // chin bar / lower shell
            {
                Ring(hc + new Vector3(0f, -0.16f, 0.01f), Vector3.up, Vector3.right, 0.11f, 0.125f),
                Ring(hc + new Vector3(0f, -0.07f, 0.01f), Vector3.up, Vector3.right, 0.14f, 0.16f)
            }, true);
            helmet.Build("Helmet", root, helmetMat);
            var stripe = new MeshBuilder();
            stripe.AddLoft(new List<Vector3[]>     // centre stripe running over the top, front to back
            {
                Ring(hc + new Vector3(-0.035f, 0f, 0f), Vector3.right, Vector3.up, 0.153f, 0.166f),
                Ring(hc + new Vector3(0.035f, 0f, 0f), Vector3.right, Vector3.up, 0.153f, 0.166f)
            }, true);
            stripe.Build("HelmetStripe", root, stripeMat, false);
            var visor = new MeshBuilder();
            visor.AddSphere(hc + new Vector3(0f, 0.005f, 0.045f), new Vector3(0.125f, 0.055f, 0.125f), 22);
            visor.Build("Visor", root, visorMat, false);
            // small rear spoiler on the helmet
            accent.AddBox(hc + new Vector3(0f, 0.06f, -0.15f), new Vector3(0.1f, 0.012f, 0.05f), Quaternion.Euler(-20f, 0f, 0f));

            body.Build("Suit", root, suitMat);
            accent.Build("SuitAccent", root, accentMat, false);
            dark.Build("Gear", root, darkMat);
            return root;
        }

        /// <summary>Tapered tube from a to b.</summary>
        private static void Limb(MeshBuilder mb, Vector3 a, Vector3 b, float ra, float rb)
        {
            Vector3 axis = (b - a).normalized;
            Vector3 refU = Mathf.Abs(Vector3.Dot(axis, Vector3.forward)) > 0.9f ? Vector3.right : Vector3.forward;
            var rings = new List<Vector3[]>();
            for (int i = 0; i <= 4; i++)
            {
                float t = i / 4f;
                float r = Mathf.Lerp(ra, rb, t) * (1f + 0.08f * Mathf.Sin(t * Mathf.PI));   // slight muscle bulge
                rings.Add(Ring(Vector3.Lerp(a, b, t), axis, refU, r, r));
            }
            mb.AddLoft(rings, true);
        }

        /// <summary>Elliptical ring around <paramref name="axis"/>; winding chosen so u × v = axis (outward normals for an axis-ordered loft).</summary>
        private static Vector3[] Ring(Vector3 c, Vector3 axis, Vector3 refU, float ru, float rv)
        {
            Vector3 u = Vector3.ProjectOnPlane(refU, axis).normalized;
            Vector3 v = Vector3.Cross(axis, u);
            var ring = new Vector3[Seg];
            for (int k = 0; k < Seg; k++)
            {
                float th = -Mathf.PI * 0.5f + 2f * Mathf.PI * k / Seg;
                ring[k] = c + u * (Mathf.Cos(th) * ru) + v * (Mathf.Sin(th) * rv);
            }
            return ring;
        }
    }
}
