using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Fenerci
{
    /// <summary>
    /// Klavye ve dokunmatik girdiyi tek yerde toplar.
    /// Dokunmatik: ekranın sol yarısında dinamik joystick, sağ altta ZIPLA / VUR / ATIL tuşları.
    /// Ekran koordinatları Unity'nin kuralıyla: (0,0) sol alt köşe.
    /// </summary>
    public class GameInput
    {
        public bool Left, Right, Up, Down, Jump, Attack, Dash, Focus;
        public bool JumpPressed, AttackPressed, DashPressed, PausePressed, FocusPressed, FocusReleased, MapPressed;
        bool prevFocus;

        public bool TouchMode; // Game.Awake'te ayarlanır (Unity API'si kurucuda çağrılamaz)
        public bool DashUnlocked;
        public bool StickActive;
        public Vector2 StickBase, StickPos;
        public float StickR = 80f;

        public struct Btn { public string id; public Vector2 pos; public float r; public bool held; }
        public readonly Btn[] Buttons = new Btn[4]; // 0 zıpla, 1 vur, 2 atıl, 3 odak

        int stickFinger = -1;
        readonly Dictionary<int, int> fingerBtn = new Dictionary<int, int>();

        public void Layout()
        {
            var sa = Screen.safeArea;
            float r = Mathf.Max(60f, Mathf.Min(Screen.width, Screen.height) * 0.09f);
            StickR = r * 1.3f;
            Buttons[0] = new Btn { id = "jump", pos = new Vector2(sa.xMax - r * 1.5f, sa.yMin + r * 1.5f), r = r };
            Buttons[1] = new Btn { id = "attack", pos = new Vector2(sa.xMax - r * 3.9f, sa.yMin + r * 1.2f), r = r };
            Buttons[2] = new Btn { id = "dash", pos = new Vector2(sa.xMax - r * 1.7f, sa.yMin + r * 4.0f), r = r * 0.85f };
            Buttons[3] = new Btn { id = "focus", pos = new Vector2(sa.xMax - r * 4.1f, sa.yMin + r * 3.5f), r = r * 0.85f };
        }

        public void Poll(bool gameplay)
        {
            JumpPressed = AttackPressed = DashPressed = PausePressed = FocusPressed = FocusReleased = MapPressed = false;
            bool kFocus = Input.GetKey(KeyCode.F) || Input.GetKey(KeyCode.L);
            if (Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.L)) FocusPressed = true;
            if (Input.GetKeyDown(KeyCode.M) || Input.GetKeyDown(KeyCode.Tab)) MapPressed = true;

            // --- klavye ---
            bool kL = Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A);
            bool kR = Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D);
            bool kU = Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W);
            bool kD = Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S);
            bool kJump = Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.Z);
            bool kAtk = Input.GetKey(KeyCode.X) || Input.GetKey(KeyCode.J);
            bool kDash = Input.GetKey(KeyCode.C) || Input.GetKey(KeyCode.K) || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Z)) JumpPressed = true;
            if (Input.GetKeyDown(KeyCode.X) || Input.GetKeyDown(KeyCode.J)) AttackPressed = true;
            if (Input.GetKeyDown(KeyCode.C) || Input.GetKeyDown(KeyCode.K) || Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift)) DashPressed = true;
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P)) PausePressed = true;

            // --- dokunmatik ---
            for (int b = 0; b < Buttons.Length; b++) Buttons[b].held = false;
            float sx = 0f, sy = 0f;
            if (!gameplay || Input.touchCount == 0) { stickFinger = -1; fingerBtn.Clear(); }
            if (gameplay)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    var t = Input.GetTouch(i);
                    TouchMode = true;
                    bool ended = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
                    if (t.phase == TouchPhase.Began)
                    {
                        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(t.fingerId)) continue;
                        int hit = -1;
                        for (int b = 0; b < Buttons.Length; b++)
                        {
                            if (b == 2 && !DashUnlocked) continue;
                            if (Vector2.Distance(t.position, Buttons[b].pos) < Buttons[b].r * 1.3f) { hit = b; break; }
                        }
                        if (hit >= 0)
                        {
                            fingerBtn[t.fingerId] = hit;
                            if (hit == 0) JumpPressed = true;
                            else if (hit == 1) AttackPressed = true;
                            else if (hit == 2) DashPressed = true;
                            else FocusPressed = true;
                        }
                        else if (t.position.x < Screen.width * 0.5f && stickFinger < 0)
                        {
                            stickFinger = t.fingerId;
                            StickBase = StickPos = t.position;
                        }
                    }
                    if (t.fingerId == stickFinger)
                    {
                        if (ended) stickFinger = -1; else StickPos = t.position;
                    }
                    if (fingerBtn.TryGetValue(t.fingerId, out int bi))
                    {
                        if (ended) fingerBtn.Remove(t.fingerId); else Buttons[bi].held = true;
                    }
                }
            }
            StickActive = stickFinger >= 0;
            if (StickActive)
            {
                Vector2 d = StickPos - StickBase;
                float len = d.magnitude;
                if (len > StickR) { StickBase += d * (1f - StickR / len); d = StickPos - StickBase; } // taban parmağı takip eder
                sx = d.x / StickR; sy = d.y / StickR;
            }

            Left = kL || sx < -0.3f;
            Right = kR || sx > 0.3f;
            Up = kU || sy > 0.55f;
            Down = kD || sy < -0.55f;
            Jump = kJump || Buttons[0].held;
            Attack = kAtk || Buttons[1].held;
            Dash = kDash || Buttons[2].held;
            Focus = kFocus || Buttons[3].held;
            FocusReleased = prevFocus && !Focus;
            prevFocus = Focus;
        }

        public void ClearPressed() { JumpPressed = AttackPressed = DashPressed = PausePressed = FocusPressed = FocusReleased = MapPressed = false; }
    }
}
