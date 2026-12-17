using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public sealed class MainMenu : MonoBehaviour
{
    internal const string SceneName = "Intro";

    [SerializeField] private Camera view;
    [SerializeField] private Shader roomShader;
    private ExamRoom room;
    private Font koreanFont;
    private GUIStyle text;
    private GUIStyle startButton;
    private GUIStyle clickArea;
    private bool loading;
    private bool showHelp;

    private void Awake()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        view.transform.SetPositionAndRotation(new Vector3(-4.8f, 2.1f, 5.7f), Quaternion.Euler(9f, 150f, 0f));
        room = new ExamRoom(roomShader);
        room.CreateStudents(ExamStage.University, preview: true);

        foreach (string name in Font.GetOSInstalledFontNames())
        {
            if (name == "Malgun Gothic" || name == "맑은 고딕")
            {
                koreanFont = Font.CreateDynamicFontFromOSFont(name, 24);
                break;
            }
        }
    }

    private void Update()
    {
        if (showHelp && Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            showHelp = false;
        else if (!showHelp && Keyboard.current?.enterKey.wasPressedThisFrame == true)
            StartGame(ExamStage.University);
    }

    private void StartGame(ExamStage stage)
    {
        if (loading)
            return;

        loading = true;
        SceneManager.LoadScene(stage.SceneName);
    }

    private void OnGUI()
    {
        text ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
        startButton ??= new GUIStyle
        {
            alignment = TextAnchor.MiddleCenter,
            font = koreanFont,
            fontSize = 17,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(0.07f, 0.16f, 0.13f) },
            hover = { textColor = new Color(0.07f, 0.16f, 0.13f) },
            active = { textColor = new Color(0.07f, 0.16f, 0.13f) }
        };
        clickArea ??= new GUIStyle(GUIStyle.none);

        float scale = Mathf.Min(Screen.width / 960f, Screen.height / 600f);
        float width = Screen.width / scale;
        float height = Screen.height / scale;
        Matrix4x4 originalMatrix = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

        float panelWidth = 540f;
        float panelHeight = 560f;
        float x = width * 0.5f - panelWidth * 0.5f;
        float y = height * 0.5f - panelHeight * 0.5f;
        Color mint = new(0.59f, 0.95f, 0.80f);
        Color cream = new(0.96f, 0.95f, 0.88f);
        Color panel = new(0.035f, 0.075f, 0.075f, 0.985f);
        Fill(new Rect(0, 0, width, height), new Color(0.015f, 0.035f, 0.035f, 0.58f));
        Fill(new Rect(x + 8, y + 10, panelWidth, panelHeight), new Color(0f, 0f, 0f, 0.28f));
        Fill(new Rect(x, y, panelWidth, panelHeight), panel);
        Fill(new Rect(x, y, 5, panelHeight), mint);

        Label(new Rect(x + 32, y + 22, 330, 54), "AI SEE YOU", 46, cream);
        Label(new Rect(x + 365, y + 30, 143, 22), "EXAM SUPERVISION", 11, mint, null,
            TextAnchor.MiddleRight);
        Label(new Rect(x + 33, y + 72, 475, 22), "감독관이 되어 시험장의 부정행위를 찾아내세요", 14,
            new Color(0.72f, 0.80f, 0.77f), koreanFont);

        Rect help = new(x + 32, y + 108, 476, 38);
        Fill(help, help.Contains(Event.current.mousePosition)
            ? new Color(0.19f, 0.32f, 0.29f) : new Color(0.11f, 0.22f, 0.20f));
        Fill(new Rect(help.x, help.yMax - 1, help.width, 1), new Color(mint.r, mint.g, mint.b, 0.45f));
        if (GUI.Button(help, "조작법·게임 설명", startButton))
            showHelp = true;

        Label(new Rect(x + 32, y + 164, 180, 18), "시험 선택", 12, mint);

        DrawStageCard(new Rect(x + 32, y + 187, 476, 62), ExamStage.University,
            "1단계  대학 시험", "1분 30초  ·  스마트 안경 사용자 2명", string.Empty, mint, cream);
        DrawStageCard(new Rect(x + 32, y + 259, 476, 62), ExamStage.Toeic,
            "2단계  TOEIC 시험", "1분  ·  안경 · 시계 · 이어폰 · 휴대전화",
            "1단계 F1 점수 80% 이상 달성 시 해금", mint, cream);
        DrawStageCard(new Rect(x + 32, y + 331, 476, 62), ExamStage.Csat,
            "3단계  수능 시험", "1분  ·  대상 수 비공개 · 단추형 카메라",
            "TOEIC F1 점수 80% 이상 달성 시 해금", mint, cream);

        Fill(new Rect(x + 32, y + 421, 476, 1), new Color(0.32f, 0.45f, 0.41f, 0.55f));
        Label(new Rect(x + 32, y + 437, 180, 18), "연습 모드", 12, mint);
        DrawStageCard(new Rect(x + 32, y + 460, 476, 62), ExamStage.Training,
            "조작 연습", "시간 제한 없음  ·  이동 · 확대 · 적발 연습", string.Empty, mint, cream);

        Label(new Rect(x + 32, y + 530, 476, 18), "ENTER 키로 1단계 바로 시작", 11,
            new Color(0.50f, 0.61f, 0.57f), null, TextAnchor.MiddleCenter);

        if (showHelp)
            DrawHelp(width, height, mint, cream);

        GUI.matrix = originalMatrix;
    }

    private void DrawStageCard(Rect rect, ExamStage stage, string title, string description,
        string unlockHint, Color buttonColor, Color textColor)
    {
        bool unlocked = stage.IsUnlocked;
        bool hovered = rect.Contains(Event.current.mousePosition);
        Color cardColor = unlocked
            ? (hovered ? new Color(0.15f, 0.29f, 0.26f) : new Color(0.085f, 0.17f, 0.16f))
            : (hovered ? new Color(0.16f, 0.23f, 0.22f) : new Color(0.075f, 0.12f, 0.12f));
        Fill(new Rect(rect.x + 3, rect.y + 4, rect.width, rect.height), new Color(0f, 0f, 0f, 0.22f));
        Fill(rect, cardColor);
        Fill(new Rect(rect.x, rect.y, hovered ? 4 : 2, rect.height), unlocked ? buttonColor : new Color(0.42f, 0.50f, 0.48f));

        string badge = stage.IsTraining ? "연습" : stage.Number.ToString("00");
        Color badgeColor = unlocked ? new Color(buttonColor.r, buttonColor.g, buttonColor.b, 0.16f)
            : new Color(0.35f, 0.41f, 0.40f, 0.22f);
        Rect badgeRect = new(rect.x + 14, rect.y + 13, 43, 36);
        Fill(badgeRect, badgeColor);
        Label(badgeRect, badge, stage.IsTraining ? 12 : 15, unlocked ? buttonColor : new Color(0.58f, 0.64f, 0.62f),
            null, TextAnchor.MiddleCenter);

        Label(new Rect(rect.x + 70, rect.y + 7, 330, 25), title, 17,
            unlocked ? textColor : new Color(0.68f, 0.72f, 0.70f));
        Label(new Rect(rect.x + 70, rect.y + 31, 350, 21), unlocked ? description : unlockHint, 12,
            unlocked ? new Color(0.68f, 0.78f, 0.74f) : new Color(0.52f, 0.59f, 0.57f));
        Label(new Rect(rect.xMax - 45, rect.y + 13, 28, 36), ">", 19,
            unlocked ? buttonColor : new Color(0.48f, 0.55f, 0.53f), null, TextAnchor.MiddleCenter);

        if (GUI.Button(rect, GUIContent.none, clickArea))
            StartGame(stage);
    }

    private void DrawHelp(float width, float height, Color mint, Color cream)
    {
        Fill(new Rect(0, 0, width, height), new Color(0.03f, 0.07f, 0.07f, 0.72f));
        Rect panel = new((width - 520f) * 0.5f, (height - 356f) * 0.5f, 520f, 356f);
        Fill(panel, new Color(0.06f, 0.11f, 0.11f, 1f));
        Fill(new Rect(panel.x, panel.y, panel.width, 3), mint);
        Label(new Rect(panel.x + 26, panel.y + 20, 468, 42), "조작법·게임 설명", 28, cream, koreanFont);
        Label(new Rect(panel.x + 26, panel.y + 72, 468, 26), "WASD  이동     마우스  시점 이동", 17, mint, koreanFont);
        Label(new Rect(panel.x + 26, panel.y + 104, 468, 26), "마우스 오른쪽 길게  확대 관찰", 17, mint, koreanFont);
        Label(new Rect(panel.x + 26, panel.y + 136, 468, 26), "E  가까운 수험생 적발     Esc  일시정지", 17, mint, koreanFont);
        Label(new Rect(panel.x + 26, panel.y + 184, 468, 25), "시험장을 돌아다니며 수상한 전자기기를 찾으세요.", 16, cream, koreanFont);
        Label(new Rect(panel.x + 26, panel.y + 214, 468, 25), "정확한 적발은 점수를 올리고, 오인 적발은 감점됩니다.", 16, cream, koreanFont);
        Label(new Rect(panel.x + 26, panel.y + 244, 468, 25), "F1 점수 80% 이상이면 다음 단계가 열립니다.", 16, cream, koreanFont);
        Rect close = new(panel.x + 26, panel.y + 294, 468, 38);
        Fill(close, close.Contains(Event.current.mousePosition) ? new Color(0.76f, 1f, 0.88f) : mint);
        if (GUI.Button(close, "확인  [Esc]", startButton))
            showHelp = false;
    }

    private void Label(Rect rect, string value, int size, Color color, Font font = null,
        TextAnchor alignment = TextAnchor.MiddleLeft)
    {
        text.font = font ?? koreanFont;
        text.fontSize = size;
        text.normal.textColor = color;
        text.alignment = alignment;
        GUI.Label(rect, value, text);
    }

    private static void Fill(Rect rect, Color color)
    {
        Color original = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = original;
    }

    private void OnDestroy()
    {
        room?.Dispose();
        if (koreanFont != null)
            Destroy(koreanFont);
    }
}

