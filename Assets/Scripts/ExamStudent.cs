using UnityEngine;

internal sealed class ExamStudent
{
    private readonly Transform head;
    private readonly Transform arm;
    private readonly Transform armLower;
    private readonly GameObject indicator;
    private readonly Transform handDevice;
    private readonly Vector3 raisedHand;
    private readonly float actionDuration;
    private readonly ExamStage stage;
    private readonly float caution;
    private readonly bool analogWatch;
    private bool checkingPocket;
    private readonly Vector3 seat;
    private readonly float restYaw;
    private float nextAction;
    private float actionTime;
    private bool reacting;
    private float exitTime;
    private Vector3 exitStart;

    internal Transform Root { get; }
    internal int Number { get; }
    internal ExamDevice Device { get; }
    internal bool IsCheating => Device != ExamDevice.None;
    internal string DeviceName => Device switch
    {
        ExamDevice.SmartGlasses => "스마트 안경",
        ExamDevice.Smartwatch => "스마트워치",
        ExamDevice.Earbud => "무선 이어폰",
        ExamDevice.Smartphone => "스마트폰",
        ExamDevice.ButtonCamera => "단추형 카메라",
        _ => string.Empty
    };
    internal bool Departing { get; private set; }

    internal ExamStudent(ExamRoom room, Transform parent, Vector3 position, int number, ExamDevice device,
        ExamStage stage)
    {
        Number = number;
        Device = device;
        this.stage = stage;
        bool training = stage.IsTraining;
        caution = training ? 0f : Random.value;
        analogWatch = !training && !IsCheating && Random.value < 0.25f;
        actionDuration = IsCheating ? stage.Behavior.duration : 1.65f;
        raisedHand = device switch
        {
            ExamDevice.SmartGlasses => new Vector3(0.19f, 1.25f, 0.03f),
            ExamDevice.Smartwatch => new Vector3(0.01f, 1.19f, 0.43f),
            ExamDevice.Earbud => new Vector3(0.18f, 1.22f, -0.03f),
            ExamDevice.Smartphone => new Vector3(0.12f, 0.95f, 0.48f),
            ExamDevice.ButtonCamera => new Vector3(0.035f, 0.98f, 0.22f),
            _ => new Vector3(0.08f, 0.98f, 0.38f)
        };
        seat = position;
        Root = new GameObject($"Student {number:00}").transform;
        Root.SetParent(parent, false);
        Root.localPosition = position;
        // Students face the board. The model below faces local +Z.
        restYaw = Random.Range(-8f, 8f);

        Color shirt = Color.HSVToRGB(Random.value, Random.Range(0.20f, 0.48f), Random.Range(0.33f, 0.62f));
        Color skin = Color.Lerp(new Color(0.44f, 0.27f, 0.18f), new Color(0.90f, 0.66f, 0.48f), Random.value);
        Color hair = Color.Lerp(new Color(0.07f, 0.06f, 0.05f), new Color(0.30f, 0.19f, 0.13f), Random.value);
        Color frame = new(0.12f, 0.15f, 0.14f);

        room.Shape("Sweater", PrimitiveType.Capsule, Root, new(0, 0.76f, 0), new(0.48f, 0.40f, 0.31f), shirt);
        room.Shape("Chest button", PrimitiveType.Sphere, Root, new(0.020f, 0.98f, 0.157f),
            new(0.061f, 0.061f, 0.026f), frame);
        Transform hitbox = room.Shape("Student target", PrimitiveType.Cube, Root, new(0, 1.03f, 0), new(0.52f, 0.85f, 0.40f), shirt, true).transform;
        hitbox.GetComponent<Renderer>().enabled = false;
        hitbox.GetComponent<Collider>().isTrigger = true;

        head = new GameObject("Head pivot").transform;
        head.SetParent(Root, false);
        head.localPosition = new Vector3(0, 1.24f, 0);
        room.Shape("Face", PrimitiveType.Sphere, head, Vector3.zero, new(0.33f, 0.39f, 0.32f), skin);
        room.Shape("Hair", PrimitiveType.Sphere, head, new(0, 0.10f, -0.035f), new(0.34f, 0.24f, 0.33f), hair);
        room.Shape("Nose", PrimitiveType.Sphere, head, new(0, -0.02f, 0.154f), new(0.06f, 0.075f, 0.075f), skin);
        bool wearsGlasses = device == ExamDevice.SmartGlasses || number % 3 != 0;
        foreach (float side in new[] { -1f, 1f })
        {
            room.Shape("Eye", PrimitiveType.Sphere, head, new(side * 0.075f, 0.028f, 0.144f),
                new(0.032f, 0.025f, 0.023f), frame);
            if (!wearsGlasses)
                continue;

            room.Shape("Frame top", PrimitiveType.Cube, head, new(side * 0.077f, 0.058f, 0.153f),
                new(0.125f, 0.016f, 0.023f), frame);
            room.Shape("Glasses arm", PrimitiveType.Cube, head, new(side * 0.145f, 0.045f, 0.06f),
                new(0.026f, 0.024f, 0.18f), frame);
        }
        if (device == ExamDevice.SmartGlasses)
        {
            room.Shape("Glasses camera housing", PrimitiveType.Cube, head, new(0.154f, 0.060f, 0.10f),
                new(0.044f, 0.040f, 0.065f), frame);
            indicator = room.Shape("Glasses status light", PrimitiveType.Sphere, head,
                new(0.178f, 0.067f, 0.107f), new(0.040f, 0.035f, 0.048f), new Color(0.18f, 1f, 0.76f));
            indicator.SetActive(false);
        }
        else if (device == ExamDevice.Earbud)
        {
            Color earbud = new(0.94f, 0.95f, 0.90f);
            room.Shape("Earbud shell", PrimitiveType.Sphere, head, new(0.158f, -0.012f, 0.019f),
                new(0.044f, 0.046f, 0.040f), earbud);
            room.Shape("Earbud stem", PrimitiveType.Cube, head, new(0.169f, -0.043f, 0.026f),
                new(0.021f, 0.053f, 0.022f), earbud);
        }
        else if (device == ExamDevice.ButtonCamera)
        {
            room.Shape("Button camera lens", PrimitiveType.Sphere, Root, new(0.020f, 0.98f, 0.174f),
                new(0.030f, 0.030f, 0.017f), new Color(0.17f, 0.36f, 0.47f));
            indicator = room.Shape("Button camera status light", PrimitiveType.Sphere, Root,
                new(0.038f, 0.968f, 0.178f), new(0.018f, 0.018f, 0.016f), new Color(1f, 0.49f, 0.22f));
            indicator.SetActive(false);
        }
        else if (analogWatch)
        {
            handDevice = new GameObject("Analog watch").transform;
            handDevice.SetParent(Root, false);
            room.Shape("Leather strap", PrimitiveType.Cube, handDevice, Vector3.zero,
                new(0.105f, 0.068f, 0.045f), new Color(0.32f, 0.17f, 0.08f));
            room.Shape("Watch dial", PrimitiveType.Sphere, handDevice, new(0, 0.035f, 0),
                new(0.074f, 0.018f, 0.074f), Color.white);
            room.Shape("Minute hand", PrimitiveType.Cube, handDevice, new(0, 0.044f, 0.013f),
                new(0.006f, 0.004f, 0.028f), frame);
            room.Shape("Hour hand", PrimitiveType.Cube, handDevice, new(0.009f, 0.044f, 0),
                new(0.020f, 0.004f, 0.006f), frame);
        }
        else if (device == ExamDevice.Smartwatch || device == ExamDevice.Smartphone)
        {
            bool watch = device == ExamDevice.Smartwatch;
            handDevice = new GameObject(watch ? "Smartwatch" : "Smartphone").transform;
            handDevice.SetParent(Root, false);
            Vector3 bodySize = watch ? new Vector3(0.084f, 0.032f, 0.093f) : new Vector3(0.098f, 0.020f, 0.172f);
            if (watch)
                room.Shape("Watch band", PrimitiveType.Cube, handDevice, Vector3.zero, new(0.105f, 0.068f, 0.052f), frame);
            room.Shape("Device case", PrimitiveType.Cube, handDevice, new(0, 0.028f, 0), bodySize, frame);
            room.Shape("Device screen", PrimitiveType.Cube, handDevice, new(0, 0.047f, 0),
                new(bodySize.x * 0.79f, 0.009f, bodySize.z * 0.79f), new Color(0.19f, 0.82f, 1f));
        }

        arm = room.Shape("Sleeve", PrimitiveType.Capsule, Root, Vector3.zero, new(0.13f, 1f, 0.13f), shirt).transform;
        armLower = room.Shape("Forearm", PrimitiveType.Capsule, Root, Vector3.zero, new(0.10f, 1f, 0.10f), skin).transform;
        nextAction = training && IsCheating ? 0.7f : Random.Range(1.5f, 6.5f);
        Pose(0f);
    }

    internal void Tick(float dt, Vector3 player)
    {
        if (Departing)
        {
            exitTime += dt;
            float t = Mathf.Clamp01(exitTime / 1.7f);
            Root.position = Vector3.Lerp(exitStart, ExamRoom.Entrance, t) + Vector3.up * (Mathf.Sin(t * 9f * Mathf.PI) * 0.045f);
            Root.forward = (ExamRoom.Entrance - exitStart).normalized;
            if (t >= 1f)
                Root.gameObject.SetActive(false);
            return;
        }

        var behavior = stage.Behavior;
        Vector3 offset = player - seat;
        offset.y = 0f;
        bool nearby = !stage.IsTraining && offset.sqrMagnitude <= behavior.radius * behavior.radius;
        // Sample the proximity reaction once per approach.
        if (nearby && !wasNearby)
            reacting = Random.value < (IsCheating ? behavior.hideChance : 0.30f);
        if (!nearby)
            reacting = false;
        wasNearby = nearby;

        nextAction -= dt;
        if (nextAction <= 0f)
        {
            actionTime = actionDuration;
            // Keep each student's random delays inside the stage limits.
            float wait = stage.IsTraining && !IsCheating ? Random.Range(4f, 8f)
                : Mathf.Lerp(behavior.minWait, behavior.maxWait, caution * 0.5f + Random.value * 0.5f);
            nextAction = actionTime + wait;
            checkingPocket = !stage.IsTraining && !IsCheating && !analogWatch && Random.value < 0.45f;
        }
        if (reacting)
            actionTime = 0f;
        actionTime = Mathf.Max(0, actionTime - dt);
        float gesture = actionTime > 0f ? Mathf.Sin(Mathf.PI * actionTime / actionDuration) : 0f;
        Pose(gesture);
        const float glanceDuration = 0.75f;
        if (Device == ExamDevice.Smartphone && !reacting && nextAction < glanceDuration)
        {
            float yaw = Mathf.Clamp(Mathf.Atan2(offset.x, offset.z) * Mathf.Rad2Deg, -65f, 65f);
            float weight = Mathf.Sin(Mathf.PI * nextAction / glanceDuration);
            head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Euler(-8f, yaw, 0f), weight);
        }
    }

    private bool wasNearby;

    private void Pose(float gesture)
    {
        float glanceDown = checkingPocket || analogWatch || Device == ExamDevice.Smartphone || Device == ExamDevice.Smartwatch ||
            Device == ExamDevice.ButtonCamera ? 31f : -15f;
        float glanceSide = Device == ExamDevice.SmartGlasses || Device == ExamDevice.Earbud ? 40f : -23f;
        head.localRotation = Quaternion.Euler(13f + gesture * glanceDown,
            restYaw + gesture * glanceSide, gesture * -9f);
        if (indicator != null)
            indicator.SetActive(gesture > 0.42f && Mathf.Repeat(actionTime, 0.48f) <= 0.26f);
        Vector3 shoulder = new(0.25f, 0.98f, 0.03f);
        Vector3 elbow = Vector3.Lerp(new(0.30f, 0.80f, 0.24f), new(0.42f, 0.96f, 0.15f), gesture);
        Vector3 destination = checkingPocket ? new Vector3(0.29f, 0.65f, 0.10f)
            : analogWatch ? new Vector3(0.01f, 1.19f, 0.43f) : raisedHand;
        Vector3 hand = Vector3.Lerp(new(0.18f, 0.85f, 0.51f), destination, gesture);
        AimLimb(arm, shoulder, elbow);
        AimLimb(armLower, elbow, hand);
        if (handDevice != null)
        {
            bool watch = analogWatch || Device == ExamDevice.Smartwatch;
            handDevice.gameObject.SetActive(watch || gesture > 0.42f);
            handDevice.localPosition = watch ? Vector3.Lerp(elbow, hand, 0.84f) : hand;
            handDevice.localRotation = Quaternion.Euler(gesture * (watch ? 45f : 60f), 0f, 0f);
        }
    }

    private static void AimLimb(Transform part, Vector3 from, Vector3 to)
    {
        Vector3 direction = to - from;
        part.localPosition = (from + to) * 0.5f;
        part.localRotation = Quaternion.FromToRotation(Vector3.up, direction);
        Vector3 scale = part.localScale;
        scale.y = direction.magnitude * 0.5f;
        part.localScale = scale;
    }

    internal void BeginExit()
    {
        Departing = true;
        exitStart = Root.position;
        foreach (Collider collider in Root.GetComponentsInChildren<Collider>())
            collider.enabled = false;
        Pose(0f);
    }
}

