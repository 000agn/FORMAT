using UnityEngine;

// Socket transforms live on the visual so the portrait inherits the same fit.
internal sealed class RifleAttachments
{
    internal static readonly string[] Labels = {
        "Muzzle brake     /     15% less pitch kick",
        "Foregrip     /     20% less weapon kick",
        "Extended barrel     /     10% more range",
        "Reflex sight     /     20% quicker ADS"
    };
    internal static readonly string[] Slots = { "Brake", "Grip", "Extension", "Optic" };
    readonly Transform[] mounts = new Transform[Slots.Length];
    readonly string key;
    readonly MeshFilter receiver;
    readonly Mesh original, bare;
    readonly Material metal;
    internal Mesh ReceiverMesh => receiver ? receiver.sharedMesh : null;

    // Only the original, faceted FORMAT rifles have an integral opaque optic.
    // Retain all submeshes and palette UVs on a runtime copy.
    static Mesh BareRail(MeshFilter filter, Transform frame, float rail)
    {
        var copy = Object.Instantiate(filter.sharedMesh);
        var vertices = copy.vertices;
        Matrix4x4 relative = frame.worldToLocalMatrix * filter.transform.localToWorldMatrix;
        for (int i = 0; i < vertices.Length; i++)
            vertices[i] = relative.MultiplyPoint3x4(vertices[i]);
        var kept = new System.Collections.Generic.List<int>();
        for (int section = 0; section < copy.subMeshCount; section++)
        {
            kept.Clear();
            int[] indices = copy.GetTriangles(section);
            for (int t = 0; t < indices.Length; t += 3)
            {
                var center = (vertices[indices[t]] + vertices[indices[t+1]] + vertices[indices[t+2]]) / 3;
                if (center.y > rail && center.z > -.15f && center.z < -.035f) continue;
                kept.Add(indices[t]);
                kept.Add(indices[t+1]);
                kept.Add(indices[t+2]);
            }
            copy.SetTriangles(kept,section,false);
        }
        return copy;
    }

    internal void Release()
    {
        if (bare) Object.Destroy(bare);
        if (metal) Object.Destroy(metal);
    }
    internal Vector3 Sight { get; private set; }
    int mask;
    int owned;
    internal static int Price(int slot) => 10 + slot * 5;
    internal bool Owns(int slot) => (owned & (1 << slot)) != 0;
    internal void Unlock(int slot)
    {
        owned |= 1 << slot;
        if (!Application.isBatchMode) PlayerPrefs.SetInt(key + ".owned", owned);
    }
    internal bool Has(int slot) => (mask & (1 << slot)) != 0;

    internal RifleAttachments(string id, Transform model, Transform muzzle, Vector3 grip, Vector3 sight, GameObject[] prefabs)
    {
        key = "FORMAT.attachments." + id;
        owned = PlayerPrefs.GetInt(key + ".owned", 0);
        mask = PlayerPrefs.GetInt(key, 0) & owned;
        metal = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        metal.color = new Color(.15f,.17f,.18f);
        metal.SetFloat("_Smoothness",.33f);
        Vector3 opticPosition = sight + Vector3.up*.026f;
        if (model.name == "SAS_Rifle" || model.name == "Trooper_BattleRifle")
        {
            receiver = model.GetComponent<MeshFilter>();
            if (receiver && receiver.sharedMesh.isReadable)
            {
                original = receiver.sharedMesh;
                float rail = model.name == "SAS_Rifle" ? .105f : .075f;
                bare = BareRail(receiver,model.parent,rail);
                opticPosition = new Vector3(0,rail+.034f,-.089f);
            }
        }
        Vector3 tip = model.InverseTransformPoint(muzzle.position);
        for (int i = 0; i < Slots.Length; i++)
        {
            string slot = Slots[i];
            Transform socket = new GameObject("Socket " + slot).transform;
            mounts[i] = socket;
            socket.SetParent(model, false);
            socket.localPosition = i == 1 ? model.InverseTransformPoint(model.parent.TransformPoint(grip)) : tip;
            socket.rotation = model.parent.rotation;
            if (i == 3) socket.position = model.parent.TransformPoint(opticPosition);
            var authored = CastleBravoWeapons.Part(model,slot+"Socket");
            if (authored) socket.SetPositionAndRotation(authored.position,authored.rotation);
            Transform part = CastleBravoWeapons.Mount("Attachments/" + slot, socket, Vector3.zero, 1, prefabs[i]);
            if (i == 3)
            {
                var center = part ? CastleBravoWeapons.Part(part,"SightCenter") : null;
                if (!part)
                {
                    void Frame(Vector3 position, Vector3 scale)
                    {
                        var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        piece.name = "Reflex housing";
                        piece.GetComponent<Collider>().enabled = false;
                        piece.transform.SetParent(socket,false);
                        piece.transform.localPosition = position;
                        piece.transform.localScale = scale;
                        piece.GetComponent<Renderer>().sharedMaterial = metal;
                    }
                    foreach (int side in new[]{-1,1})
                        Frame(Vector3.right * (.025f*side),new(.005f,.047f,.02f));
                    Frame(Vector3.up*.023f,new(.055f,.005f,.02f));
                    Frame(Vector3.down*.032f,new(.055f,.024f,.055f));
                }
                Sight = model.parent.InverseTransformPoint(center ? center.position : socket.position);
                continue;
            }
            if (!part)
            {
                var shape = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                shape.name = slot;
                shape.GetComponent<Collider>().enabled = false;
                shape.transform.SetParent(socket, false);
                float length = i == 0 ? .065f : .12f;
                float width = i == 2 ? .029f : .043f;
                shape.transform.localScale = new Vector3(width, length / 2, width);
                shape.transform.localPosition = (i == 1 ? Vector3.down : Vector3.forward) * length / 2;
                if (i != 1) shape.transform.localRotation = Quaternion.Euler(90,0,0);
                shape.GetComponent<Renderer>().sharedMaterial = metal;
            }
        }
        Apply();
    }

    internal void Toggle(int slot)
    {
        if (!Owns(slot)) return;
        mask ^= 1 << slot;
        if (Has(slot) && (slot == 0 || slot == 2)) mask &= ~(1 << (2 - slot));
        if (!Application.isBatchMode) PlayerPrefs.SetInt(key, mask);
        Apply();
    }

    void Apply()
    {
        if (bare) receiver.sharedMesh = Has(3) ? bare : original;
        for (int i = 0; i < mounts.Length; i++) mounts[i].gameObject.SetActive(Has(i));
    }
}
