using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public sealed class ExamSession : MonoBehaviour
{
    private const float WalkingSpeed = 3f;
    private const float StepDistance = 1.15f;
    private const float AccusationDistance = 1.5f;
    private const float PassScore = 80f;
    private const float NormalFov = 64f;
    private static readonly Color Ink = new(0.06f, 0.11f, 0.11f, 0.97f);
    private static readonly Color Mint = new(0.59f, 0.95f, 0.80f);
    private static readonly Color Cream = new(0.96f, 0.95f, 0.88f);
    private static readonly Color Coral = new(1f, 0.62f, 0.54f);
    private enum State { Paused, Playing, Confirming, Results }

    [SerializeField] private Camera view;
    [SerializeField] private Shader roomShader;
    private ExamRoom room;
    private ExamAudio sounds;
    private ExamStage stage;
    private List<ExamStudent> students;
    private CharacterController controller;
    private State state;
    private ExamStudent target;
    private ExamStudent accused;
    private float remaining;
    private float feedbackTime;
    private float yaw;
    private float pitch;
    private float fallSpeed;
    private float distanceSinceStep;
    private int caught;
    private int falseAccusations;
    private bool zooming;
    private bool feedbackIsCorrect;
    private ExamStage unlockedStage;
    private bool preview;
    private bool movedInPractice;
    private bool zoomedInPractice;
    private string feedback;
    private Texture2D scope;
    private GUIStyle label;
    private GUIStyle button;
    private Font koreanFont;

    private int cheaters;
    private float Score => 200f * caught / (caught + falseAccusations + cheaters);

    private void Awake()
    {
        foreach (string fontName in Font.GetOSInstalledFontNames())
        {
            if (fontName == "Malgun Gothic" || fontName == "맑은 고딕")
            {
                koreanFont = Font.CreateDynamicFontFromOSFont(fontName, 24);
                break;
            }
        }
        sounds = new ExamAudio(gameObject);
        controller = gameObject.AddComponent<CharacterController>();
        controller.height = 1.78f;
        controller.radius = 0.25f;
        controller.center = Vector3.up * 0.89f;
        controller.stepOffset = 0.18f;
        yaw = transform.eulerAngles.y;
        view.transform.SetParent(transform, false);
        view.transform.localPosition = Vector3.up * 1.62f;
        view.transform.localRotation = Quaternion.identity;
        view.fieldOfView = NormalFov;
        view.nearClipPlane = 0.05f;
        stage = ExamStage.FromScene(gameObject.scene.name);
        preview = !stage.IsUnlocked;
        remaining = stage.Duration;
        room = new ExamRoom(roomShader);
        students = room.CreateStudents(stage);
        foreach (ExamStudent student in students)
        {
            if (student.IsCheating)
                cheaters++;
        }
        Physics.SyncTransforms();
    }

    private void Start()
    {
        ChangeState(State.Playing);
        sounds.BeginExam();
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;
        bool escape = keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
        bool pausePressed = escape || (keyboard != null && keyboard.tabKey.wasPressedThisFrame);
        switch (state)
        {
            case State.Paused:
                if (pausePressed)
                    ChangeState(State.Playing);
                return;
            case State.Results:
                if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
                    Restart();
                return;
        }

        float dt = Time.deltaTime;
        if (!stage.IsTraining)
            remaining = Mathf.Max(0f, remaining - dt);
        feedbackTime = Mathf.Max(0f, feedbackTime - dt);
        foreach (ExamStudent student in students)
        {
            if (student.Root.gameObject.activeSelf)
                student.Tick(dt, transform.position);
        }

        if ((!stage.IsTraining && remaining <= 0f) || (caught == cheaters && feedbackTime <= 0f))
        {
            accused = null;
            ChangeState(State.Results);
            return;
        }
        if (caught == cheaters)
            return;

        if (state == State.Confirming)
        {
            if (escape || (keyboard != null && keyboard.nKey.wasPressedThisFrame))
                ResolveAccusation(false);
            else if (keyboard != null && keyboard.yKey.wasPressedThisFrame)
                ResolveAccusation(true);
            return;
        }
        if (pausePressed || Cursor.lockState != CursorLockMode.Locked)
        {
            ChangeState(State.Paused);
            return;
        }

        if (mouse != null)
        {
            Vector2 delta = mouse.delta.ReadValue();
            if (!zooming && mouse.rightButton.isPressed)
                sounds.OpenMagnifier();
            zooming = mouse.rightButton.isPressed;
            if (stage.IsTraining && zooming)
                zoomedInPractice = true;
            float sensitivity = zooming ? 0.055f : 0.11f;
            yaw += delta.x * sensitivity;
            pitch = Mathf.Clamp(pitch - delta.y * sensitivity, -75f, 75f);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            view.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }
        else
        {
            zooming = false;
        }
        view.fieldOfView = zooming
            ? 2f * Mathf.Atan(Mathf.Tan(NormalFov * Mathf.Deg2Rad * 0.5f) * 0.5f) * Mathf.Rad2Deg
            : NormalFov;

        Walk(keyboard, dt);
        target = FindTarget();
        if (target != null && keyboard != null && keyboard.eKey.wasPressedThisFrame)
        {
            accused = target;
            ChangeState(State.Confirming);
        }
    }

    private void Walk(Keyboard keyboard, float dt)
    {
        Vector2 move = Vector2.zero;
        if (keyboard != null)
        {
            move.x = (keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed ? 1 : 0);
            move.y = (keyboard.wKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed ? 1 : 0);
        }
        move = Vector2.ClampMagnitude(move, 1f);
        Vector3 direction = transform.right * move.x + transform.forward * move.y;
        fallSpeed = controller.isGrounded ? -2f : fallSpeed - 18f * dt;
        Vector3 previousPosition = transform.position;
        controller.Move((direction * WalkingSpeed + Vector3.up * fallSpeed) * dt);
        if (controller.isGrounded)
        {
            Vector3 displacement = transform.position - previousPosition;
            displacement.y = 0f;
            distanceSinceStep += displacement.magnitude;
            if (distanceSinceStep >= StepDistance)
            {
                distanceSinceStep -= StepDistance;
                if (stage.IsTraining)
                    movedInPractice = true;
                sounds.PlayFootstep();
            }
        }
    }

    private ExamStudent FindTarget()
    {
        if (!Physics.Raycast(view.transform.position, view.transform.forward, out RaycastHit hit,
                AccusationDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
            return null;
        foreach (ExamStudent student in students)
        {
            if (!student.Departing && hit.transform.IsChildOf(student.Root))
                return student;
        }
        return null;
    }

    private void ResolveAccusation(bool confirmed)
    {
        if (state != State.Confirming || accused == null)
            return;
        if (confirmed)
        {
            feedbackIsCorrect = accused.IsCheating;
            if (feedbackIsCorrect)
                caught++;
            else
                falseAccusations++;
            feedback = feedbackIsCorrect
                ? $"{accused.Number:00}번 좌석: {accused.DeviceName} 적발"
                : $"{accused.Number:00}번 좌석은 부정행위자가 아닙니다.";
            feedbackTime = 2f;
            accused.BeginExit();
            sounds.Accusation(feedbackIsCorrect);
        }
        accused = null;
        target = null;
        ChangeState(State.Playing);
    }

    private void ChangeState(State next)
    {
        state = next;
        if (next == State.Results)
        {
            bool passed = stage.IsTraining ? caught == cheaters : Score >= PassScore;
            if (passed && !preview && !stage.IsTraining)
                unlockedStage = stage.UnlockNext();
            sounds.EndExam(passed);
        }
        zooming = false;
        view.fieldOfView = NormalFov;
        Cursor.lockState = next == State.Playing ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = next != State.Playing;
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus && state == State.Playing)
            ChangeState(State.Paused);
    }

    private void Restart()
    {
        SceneManager.LoadScene(gameObject.scene.name);
    }

    private void ReturnToMainMenu()
    {
        SceneManager.LoadScene(MainMenu.SceneName);
    }

    private void OnDestroy()
    {
        room?.Dispose();
        sounds?.Dispose();
        if (scope != null)
            Destroy(scope);
        if (koreanFont != null)
            Destroy(koreanFont);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void OnGUI()
    {
        label ??= new GUIStyle(GUI.skin.label);
        button ??= new GUIStyle(GUI.skin.button)
        {
            font = koreanFont, fontSize = 16, fontStyle = FontStyle.Bold
        };
        label.font = koreanFont;
        button.font = koreanFont;

        float scale = Mathf.Min(Screen.width / 960f, Screen.height / 540f);
        float width = Screen.width / scale;
        float height = Screen.height / scale;
        Matrix4x4 originalMatrix = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

        if (state == State.Results)
        {
            DrawResults(width, height);
        }
        else
        {
            DrawHud(width, height);
            if (state == State.Confirming && accused != null)
            {
                Rect panel = Modal(width, height, 384, 170);
                Label(panel.x + 22, panel.y + 20, 340, 32, $"{accused.Number:00}번 좌석을 적발할까요?", 23, Cream);
                Label(panel.x + 22, panel.y + 60, 340, 25, "확인 중에도 시험 시간은 흐릅니다.", 15, Mint);
                if (GUI.Button(new Rect(panel.x + 22, panel.y + 109, 155, 38), "취소  [N]", button))
                    ResolveAccusation(false);
                if (GUI.Button(new Rect(panel.x + 207, panel.y + 109, 155, 38), "적발  [Y]", button))
                    ResolveAccusation(true);
            }
            else if (state == State.Paused)
            {
                Rect panel = Modal(width, height, 340, 243);
                Label(panel.x + 22, panel.y + 23, 296, 38, "시험 일시정지", 27, Cream);
                if (GUI.Button(new Rect(panel.x + 22, panel.y + 70, 296, 38), "계속하기  [Esc]", button))
                    ChangeState(State.Playing);
                if (GUI.Button(new Rect(panel.x + 22, panel.y + 122, 296, 38), "시험 다시 시작", button))
                    Restart();
                if (GUI.Button(new Rect(panel.x + 22, panel.y + 174, 296, 38), "인트로로 돌아가기", button))
                    ReturnToMainMenu();
            }
        }
        GUI.matrix = originalMatrix;
    }

    private void DrawHud(float width, float height)
    {
        if (zooming)
            DrawScope(width, height);
        Fill(new Rect(18, 17, 202, 64), Ink);
        string title = stage.IsTraining ? "조작 연습" : $"{stage.Number}단계  /  {stage.Name}";
        Label(29, 23, 180, 20, title, 13, Mint);
        string detected = stage.ShowTargetCount ? $"적발  {caught} / {cheaters}" : $"적발  {caught}";
        Label(29, 43, 180, 27, detected, 19, Cream);
        int seconds = Mathf.CeilToInt(remaining);
        Fill(new Rect(width - 118, 17, 100, 53), Ink);
        if (stage.IsTraining)
            Label(width - 108, 21, 85, 43, "시간 무제한", 15, Mint);
        else
            Label(width - 104, 21, 80, 43, $"{seconds / 60:00}:{seconds % 60:00}", 25,
                seconds <= 20 ? Coral : Cream);
        if (preview)
            Label(width - 210, 72, 192, 24, "미리보기 / 진행 저장 안 됨", 12, Mint, TextAnchor.MiddleRight);

        if (state == State.Playing)
        {
            float noticeCenter = width * 0.5f;
            Fill(new Rect(noticeCenter - 205, 17, 410, 30), Ink);
            Label(noticeCenter - 200, 18, 400, 28, "Esc를 누르면 일시정지 메뉴가 열립니다", 14, Mint,
                TextAnchor.MiddleCenter);
        }

        if (state == State.Playing)
        {
            float x = width * 0.5f;
            float y = height * 0.5f;
            Fill(new Rect(x - 5, y - 1, 10, 2), target != null ? Mint : Cream);
            Fill(new Rect(x - 1, y - 5, 2, 10), target != null ? Mint : Cream);
            if (target != null)
            {
                Fill(new Rect(x - 95, y + 17, 190, 28), Ink);
                Label(x - 90, y + 18, 180, 25, $"[E] {target.Number:00}번 좌석 적발", 15, Mint, TextAnchor.MiddleCenter);
            }
        }
        if (feedbackTime > 0f)
        {
            float center = width * 0.5f;
            Fill(new Rect(center - 200, height - 70, 400, 36), Ink);
            Label(center - 194, height - 69, 388, 34, feedback, 17,
                feedbackIsCorrect ? Mint : Coral, TextAnchor.MiddleCenter);
        }
        else if (stage.IsTraining && state == State.Playing)
        {
            string instruction = !movedInPractice ? "WASD로 앞줄 가운데 수험생에게 다가가세요."
                : !zoomedInPractice ? "마우스 오른쪽 버튼을 길게 눌러 안경의 불빛을 찾으세요."
                : "가까이에서 수험생을 조준하고 E를 누른 뒤 적발을 확인하세요.";
            float center = width * 0.5f;
            Fill(new Rect(center - 230, height - 64, 460, 37), Ink);
            Label(center - 220, height - 64, 440, 37, instruction, 15, Mint, TextAnchor.MiddleCenter);
        }
    }

    private void DrawResults(float width, float height)
    {
        int missed = cheaters - caught;
        float score = Score;
        bool cleared = stage.IsTraining ? caught == cheaters : score >= PassScore;
        bool campaignCleared = cleared && !preview && stage == ExamStage.Csat;
        ExamStage next = cleared && !preview ? stage.Next : null;
        float panelHeight = unlockedStage != null || campaignCleared ? 317f : 289f;
        Rect panel = Modal(width, height, 420, panelHeight + (next != null ? 48f : 0f));
        Label(panel.x + 24, panel.y + 23, 370, 22, $"{stage.BoardTitle} / 결과", 14, Mint);
        string outcome = stage.IsTraining ? "연습 완료" : cleared ? "단계 통과" : "단계 미통과";
        Label(panel.x + 24, panel.y + 49, 370, 48, outcome, 32,
            cleared ? Mint : Coral);
        string scoreLine = stage.IsTraining ? "스마트 안경을 정확히 찾아냈습니다" : $"F1 점수  {score:0.0}%     /     통과 기준  {PassScore:0}%";
        Label(panel.x + 24, panel.y + 108, 370, 26, scoreLine, 18, Cream);
        Label(panel.x + 24, panel.y + 147, 370, 24, $"적발  {caught}      놓침  {missed}      오인 적발  {falseAccusations}", 15, Cream);
        Label(panel.x + 24, panel.y + 186, 370, 24,
            preview ? "미리보기 / 진행 상황이 저장되지 않았습니다" : !stage.IsTraining && remaining <= 0f ? "시험 시간이 종료되었습니다" : "모든 부정행위 도구를 찾았습니다", 15, Cream);
        if (unlockedStage != null)
            Label(panel.x + 24, panel.y + 211, 370, 24, $"{unlockedStage.Number}단계 {unlockedStage.Name} 해금", 16, Mint);
        else if (campaignCleared)
            Label(panel.x + 24, panel.y + 211, 370, 24, "세 시험을 모두 완료했습니다", 16, Mint);
        float actions = panel.yMax - 56;
        if (next != null && GUI.Button(new Rect(panel.x + 24, actions - 48, 372, 38),
                $"다음 단계로  ·  {next.Number}단계 {next.Name}", button))
            SceneManager.LoadScene(next.SceneName);
        if (GUI.Button(new Rect(panel.x + 24, actions, 176, 36), "다시 하기  [R]", button))
            Restart();
        if (GUI.Button(new Rect(panel.x + 220, actions, 176, 36), "인트로로 돌아가기", button))
            ReturnToMainMenu();
    }

    private void DrawScope(float width, float height)
    {
        if (scope == null)
        {
            const int size = 256;
            scope = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float radius = new Vector2(x - 127.5f, y - 127.5f).magnitude;
                    pixels[y * size + x] = radius < 120f ? new Color32(0, 0, 0, 0)
                        : radius < 122f ? new Color32(142, 221, 193, 255)
                        : new Color32(7, 13, 13, 255);
                }
            }
            scope.SetPixels32(pixels);
            scope.Apply(false, true);
        }

        float sizeOnScreen = height * 0.8f;
        float left = (width - sizeOnScreen) * 0.5f;
        float top = (height - sizeOnScreen) * 0.5f;
        Color mask = new(7f / 255f, 13f / 255f, 13f / 255f);
        Fill(new Rect(0, 0, left + 1, height), mask);
        Fill(new Rect(left + sizeOnScreen - 1, 0, left + 1, height), mask);
        Fill(new Rect(left, 0, sizeOnScreen, top + 1), mask);
        Fill(new Rect(left, top + sizeOnScreen - 1, sizeOnScreen, top + 1), mask);
        GUI.DrawTexture(new Rect(left, top, sizeOnScreen, sizeOnScreen), scope);
    }

    private static Rect Modal(float width, float height, float panelWidth, float panelHeight)
    {
        Fill(new Rect(0, 0, width, height), new Color(0.03f, 0.07f, 0.07f, 0.63f));
        Rect panel = new((width - panelWidth) * 0.5f, (height - panelHeight) * 0.5f, panelWidth, panelHeight);
        Fill(panel, Ink);
        Fill(new Rect(panel.x, panel.y, panel.width, 3), Mint);
        return panel;
    }

    private void Label(float x, float y, float width, float height, string value, int size, Color color,
        TextAnchor alignment = TextAnchor.MiddleLeft)
    {
        label.fontSize = size;
        label.fontStyle = FontStyle.Bold;
        label.normal.textColor = color;
        label.alignment = alignment;
        GUI.Label(new Rect(x, y, width, height), value, label);
    }

    private static void Fill(Rect rect, Color color)
    {
        Color oldColor = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = oldColor;
    }
}
