using System.Collections.Generic;
using UnityEngine;

internal sealed class ExamRoom
{
    internal static readonly Vector3 Entrance = new(4.6f, 0f, -5.9f);
    private readonly Transform root;
    private readonly Shader shader;
    private readonly Dictionary<Color, Material> materials = new();

    internal ExamRoom(Shader roomShader)
    {
        root = new GameObject("Exam room").transform;
        shader = roomShader;
        if (shader == null)
            shader = Shader.Find("Standard");
    }

    internal List<ExamStudent> CreateStudents(ExamStage stage, bool preview = false)
    {
        Color plaster = new(0.72f, 0.76f, 0.69f);
        Color wood = new(0.51f, 0.32f, 0.19f);
        Color metal = new(0.16f, 0.20f, 0.20f);
        Color white = new(0.92f, 0.91f, 0.83f);

        Box("Floor", new(0, -0.12f, 0), new(12, 0.24f, 14), new Color(0.38f, 0.40f, 0.36f), true);
        Box("Ceiling", new(0, 3.5f, 0), new(12, 0.18f, 14), white, true);
        Box("Front wall", new(0, 1.75f, 7), new(12, 3.5f, 0.2f), plaster, true);
        Box("Rear wall", new(0, 1.75f, -7), new(12, 3.5f, 0.2f), plaster, true);
        foreach (int side in new[] { -1, 1 })
        {
            Box("Side wall", new(side * 6f, 1.75f, 0), new(0.2f, 3.5f, 14), plaster, true);
            Box("Baseboard", new(side * 5.86f, 0.12f, 0), new(0.08f, 0.24f, 14), wood, false);
        }

        Box("Board frame", new(0, 2f, 6.82f), new(6.8f, 1.6f, 0.18f), wood, false);
        Box("Chalkboard", new(0, 2f, 6.70f), new(6.55f, 1.36f, 0.12f), new Color(0.09f, 0.20f, 0.17f), false);
        Label(stage.BoardTitle, new(0, 2.13f, 6.61f), 0.19f, white, root);
        Label("SILENCE PLEASE", new(0, 1.81f, 6.61f), 0.10f, white, root);
        Box("Exit door", new(4.65f, 1.15f, -6.86f), new(1.08f, 2.3f, 0.12f), wood, false);
        Box("Door handle", new(4.30f, 1.05f, -6.76f), new(0.16f, 0.04f, 0.08f), metal, false);
        Box("Exit sign", new(4.65f, 2.53f, -6.82f), new(0.8f, 0.26f, 0.10f), new Color(0.08f, 0.34f, 0.23f), false);
        Label("EXIT", new(4.65f, 2.53f, -6.74f), 0.09f, white, root, 180f);

        for (int row = 0; row < 3; row++)
        {
            float z = -3.1f + row * 3.35f;
            Box("Window frame", new(-5.85f, 2.28f, z), new(0.14f, 1.42f, 2.1f), metal, false);
            Box("Window", new(-5.75f, 2.28f, z), new(0.10f, 1.23f, 1.92f), new Color(0.44f, 0.66f, 0.73f), false);
            Box("Window divider", new(-5.68f, 2.28f, z), new(0.06f, 1.30f, 0.07f), metal, false);
            Box("Window sill", new(-5.69f, 1.58f, z), new(0.36f, 0.08f, 2.15f), white, false);
            for (int column = -1; column <= 1; column += 2)
            {
                Box("Ceiling light", new(column * 2.7f, 3.35f, z), new(1.45f, 0.09f, 0.40f), white, false);
                var light = new GameObject("Classroom light").AddComponent<Light>();
                light.transform.SetParent(root, false);
                light.transform.localPosition = new Vector3(column * 2.7f, 3.18f, z);
                light.type = LightType.Point;
                light.range = 7f;
                light.intensity = 2.3f;
            }
        }

        var seats = new List<int>();
        for (int i = 0; i < 9; i++)
            seats.Add(i);
        var devicesBySeat = new ExamDevice[seats.Count];
        if (stage.IsTraining)
        {
            devicesBySeat[7] = ExamDevice.SmartGlasses;
        }
        else if (!preview)
        {
            foreach (ExamDevice device in stage.CreateDeviceRoster())
            {
                int pick = Random.Range(0, seats.Count);
                devicesBySeat[seats[pick]] = device;
                seats.RemoveAt(pick);
            }
        }

        var students = new List<ExamStudent>();
        for (int i = 0; i < 9; i++)
        {
            Vector3 seat = new(-3.5f + (i % 3) * 3.5f, 0f, -3.5f + (i / 3) * 3.05f);
            Vector3 desk = seat + new Vector3(0, 0, 0.68f);
            Box("Desk", desk + Vector3.up * 0.76f, new(1.35f, 0.08f, 0.66f), wood, true);
            foreach (int side in new[] { -1, 1 })
                Box("Desk support", desk + new Vector3(side * 0.57f, 0.37f, 0), new(0.09f, 0.74f, 0.53f), metal, true);
            Box("Paper", desk + new Vector3(-0.13f, 0.81f, 0.01f), new(0.32f, 0.012f, 0.40f), white, false);
            Box("Pencil", desk + new Vector3(0.18f, 0.82f, 0.05f), new(0.025f, 0.024f, 0.23f), new Color(0.84f, 0.57f, 0.25f), false);
            Label((i + 1).ToString("00"), desk + new Vector3(0, 0.69f, -0.34f), 0.10f, white, root);
            Box("Chair seat", seat + new Vector3(0, 0.42f, -0.03f), new(0.53f, 0.07f, 0.47f), wood, false);
            Box("Chair back", seat + new Vector3(0, 0.67f, -0.25f), new(0.53f, 0.46f, 0.08f), wood, false);
            students.Add(new ExamStudent(this, root, seat, i + 1, devicesBySeat[i], stage.IsTraining));
        }

        return students;
    }

    internal GameObject Shape(string name, PrimitiveType type, Transform parent, Vector3 position,
        Vector3 scale, Color color, bool solid = false)
    {
        GameObject item = GameObject.CreatePrimitive(type);
        item.name = name;
        item.transform.SetParent(parent, false);
        item.transform.localPosition = position;
        item.transform.localScale = scale;
        if (!materials.TryGetValue(color, out Material material))
        {
            material = new Material(shader) { color = color };
            materials.Add(color, material);
        }
        item.GetComponent<Renderer>().sharedMaterial = material;
        item.GetComponent<Collider>().enabled = solid;
        return item;
    }

    private void Box(string name, Vector3 position, Vector3 scale, Color color, bool solid)
    {
        Shape(name, PrimitiveType.Cube, root, position, scale, color, solid);
    }

    private static void Label(string value, Vector3 position, float size, Color color, Transform parent,
        float yaw = 0f)
    {
        var label = new GameObject(value).AddComponent<TextMesh>();
        label.transform.SetParent(parent, false);
        label.transform.localPosition = position;
        label.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.GetComponent<MeshRenderer>().sharedMaterial = label.font.material;
        label.text = value;
        label.anchor = TextAnchor.MiddleCenter;
        label.alignment = TextAlignment.Center;
        label.fontSize = 64;
        label.characterSize = size * 0.13f;
        label.color = color;
    }

    internal void Dispose()
    {
        foreach (Material material in materials.Values)
            Object.Destroy(material);
    }
}
