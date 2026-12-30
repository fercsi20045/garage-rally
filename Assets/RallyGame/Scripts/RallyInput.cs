using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Billentyűzet + kontroller beolvasása akár 4 helyi osztottképernyős játékoshoz is.
public static class RallyInput
{
    public static float Throttle => GetCarInput(0, 1).throttle;
    public static float Brake => GetCarInput(0, 1).brake;
    public static float Steer => GetCarInput(0, 1).steer;
    public static bool Handbrake => GetCarInput(0, 1).handbrake;
    public static bool Boost => GetCarInput(0, 1).boost;

    public static bool RespawnPressed => RespawnPressedFor(0, 1);
    public static bool CameraPressed => CameraPressedFor(0, 1);

    public static int PadCount
    {
        get
        {
#if ENABLE_INPUT_SYSTEM
            return Gamepad.all.Count;
#else
            return 0;
#endif
        }
    }

    public static bool HasPadFor(int playerIdx)
    {
#if ENABLE_INPUT_SYSTEM
        return playerIdx >= 0 && playerIdx < Gamepad.all.Count;
#else
        return false;
#endif
    }

    public static string ControlsLabel(int playerIdx)
    {
        if (HasPadFor(playerIdx))
            return $"KONTROLLER #{playerIdx + 1}: RT Gáz | LT Fék | Bal kar Kormány | A Kézifék | LB Boost | X Tárgy | RB Kamera | Y Vissza";
        switch (playerIdx)
        {
            case 0: return "WASD + Space (Drift) + Bal Shift (Nitro) + E (Tárgy) + C/R";
            case 1: return "Nyilak + Jobb Ctrl (Drift) + Jobb Shift (Nitro) + Backspace/RAlt (Tárgy) + . / ,";
            case 2: return "IJKL + U (Drift) + O (Nitro) + 9 (Tárgy) + P / N";
            case 3: return "Num 8456 (vagy TGFH) + Num 7/V (Drift) + Num 9/B (Nitro) + Num 0 (Tárgy)";
            default: return "Gamepad";
        }
    }

    public static CarInput GetCarInput(int playerIdx, int totalHumans)
    {
        var inp = new CarInput();
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        var pads = Gamepad.all;
        Gamepad g = playerIdx < pads.Count ? pads[playerIdx] : (totalHumans == 1 ? Gamepad.current : null);

        if (k != null)
        {
            if (totalHumans <= 1 && playerIdx == 0)
            {
                if (k.wKey.isPressed || k.upArrowKey.isPressed) inp.throttle = 1f;
                if (k.sKey.isPressed || k.downArrowKey.isPressed) inp.brake = 1f;
                if (k.aKey.isPressed || k.leftArrowKey.isPressed) inp.steer -= 1f;
                if (k.dKey.isPressed || k.rightArrowKey.isPressed) inp.steer += 1f;
                inp.handbrake = k.spaceKey.isPressed;
                inp.boost = k.leftShiftKey.isPressed || k.rightShiftKey.isPressed;
            }
            else if (playerIdx == 0)
            {
                if (k.wKey.isPressed) inp.throttle = 1f;
                if (k.sKey.isPressed) inp.brake = 1f;
                if (k.aKey.isPressed) inp.steer -= 1f;
                if (k.dKey.isPressed) inp.steer += 1f;
                inp.handbrake = k.spaceKey.isPressed;
                inp.boost = k.leftShiftKey.isPressed || k.qKey.isPressed;
            }
            else if (playerIdx == 1)
            {
                if (k.upArrowKey.isPressed) inp.throttle = 1f;
                if (k.downArrowKey.isPressed) inp.brake = 1f;
                if (k.leftArrowKey.isPressed) inp.steer -= 1f;
                if (k.rightArrowKey.isPressed) inp.steer += 1f;
                inp.handbrake = k.rightCtrlKey.isPressed || k.slashKey.isPressed;
                inp.boost = k.rightShiftKey.isPressed;
            }
            else if (playerIdx == 2)
            {
                if (k.iKey.isPressed) inp.throttle = 1f;
                if (k.kKey.isPressed) inp.brake = 1f;
                if (k.jKey.isPressed) inp.steer -= 1f;
                if (k.lKey.isPressed) inp.steer += 1f;
                inp.handbrake = k.uKey.isPressed;
                inp.boost = k.oKey.isPressed;
            }
            else if (playerIdx == 3)
            {
                if (k.numpad8Key.isPressed || k.tKey.isPressed) inp.throttle = 1f;
                if (k.numpad5Key.isPressed || k.gKey.isPressed) inp.brake = 1f;
                if (k.numpad4Key.isPressed || k.fKey.isPressed) inp.steer -= 1f;
                if (k.numpad6Key.isPressed || k.hKey.isPressed) inp.steer += 1f;
                inp.handbrake = k.numpad7Key.isPressed || k.vKey.isPressed;
                inp.boost = k.numpad9Key.isPressed || k.bKey.isPressed;
            }
        }

        if (g != null)
        {
            // Analóg ravasz: kis holtzónával arányos gáz / fékerő (RT = gáz, LT = fék)
            float rt = g.rightTrigger.ReadValue();
            float lt = g.leftTrigger.ReadValue();
            rt = rt > 0.025f ? Mathf.Clamp01((rt - 0.025f) / 0.975f) : 0f;
            lt = lt > 0.025f ? Mathf.Clamp01((lt - 0.025f) / 0.975f) : 0f;
            inp.throttle = Mathf.Max(inp.throttle, rt);
            inp.brake = Mathf.Max(inp.brake, lt);

            float gs = g.leftStick.x.ReadValue();
            float absGs = Mathf.Abs(gs);
            gs = absGs > 0.06f ? Mathf.Sign(gs) * Mathf.Clamp01((absGs - 0.06f) / 0.94f) : 0f;
            if (g.dpad.left.isPressed) gs = -1f;
            if (g.dpad.right.isPressed) gs = 1f;
            if (Mathf.Abs(gs) > Mathf.Abs(inp.steer)) inp.steer = gs;
            inp.handbrake |= g.buttonSouth.isPressed;   // A = kézifék
            inp.boost |= g.leftShoulder.isPressed;      // LB = boost
        }
#else
        if (playerIdx == 0)
        {
            inp.throttle = Mathf.Max(0f, Input.GetAxis("Vertical"));
            inp.brake = Mathf.Max(0f, -Input.GetAxis("Vertical"));
            inp.steer = Input.GetAxis("Horizontal");
            inp.handbrake = Input.GetKey(KeyCode.Space);
            inp.boost = Input.GetKey(KeyCode.LeftShift);
        }
#endif
        inp.steer = Mathf.Clamp(inp.steer, -1f, 1f);
        return inp;
    }

    public static bool ItemPressedFor(int playerIdx, int totalHumans)
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        var pads = Gamepad.all;
        Gamepad g = playerIdx < pads.Count ? pads[playerIdx] : (totalHumans == 1 ? Gamepad.current : null);
        bool gPress = g != null && g.buttonWest.wasPressedThisFrame; // X = tárgy aktiválása
        if (k == null) return gPress;
        if (playerIdx == 0)
            return k.eKey.wasPressedThisFrame || (totalHumans <= 1 && (k.qKey.wasPressedThisFrame || k.fKey.wasPressedThisFrame)) || gPress;
        if (playerIdx == 1)
            return k.backspaceKey.wasPressedThisFrame || k.rightAltKey.wasPressedThisFrame || k.backslashKey.wasPressedThisFrame || gPress;
        if (playerIdx == 2)
            return k.digit9Key.wasPressedThisFrame || k.yKey.wasPressedThisFrame || gPress;
        if (playerIdx == 3)
            return k.numpad0Key.wasPressedThisFrame || k.numpadMultiplyKey.wasPressedThisFrame || gPress;
        return gPress;
#else
        return playerIdx == 0 && Input.GetKeyDown(KeyCode.E);
#endif
    }

    public static bool ItemHeldFor(int playerIdx, int totalHumans)
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        var pads = Gamepad.all;
        Gamepad g = playerIdx < pads.Count ? pads[playerIdx] : (totalHumans == 1 ? Gamepad.current : null);
        bool gHeld = g != null && g.buttonWest.isPressed;
        if (k == null) return gHeld;
        if (playerIdx == 0)
            return k.eKey.isPressed || (totalHumans <= 1 && (k.qKey.isPressed || k.fKey.isPressed)) || gHeld;
        if (playerIdx == 1)
            return k.backspaceKey.isPressed || k.rightAltKey.isPressed || k.backslashKey.isPressed || gHeld;
        if (playerIdx == 2)
            return k.digit9Key.isPressed || k.yKey.isPressed || gHeld;
        if (playerIdx == 3)
            return k.numpad0Key.isPressed || k.numpadMultiplyKey.isPressed || gHeld;
        return gHeld;
#else
        return playerIdx == 0 && Input.GetKey(KeyCode.E);
#endif
    }

    // Rakéta hátrafelé lövése: kontrolleren bal kar / D-Pad lefelé (vagy S/Le billentyű)
    public static bool AimBackFor(int playerIdx, int totalHumans)
    {
#if ENABLE_INPUT_SYSTEM
        var pads = Gamepad.all;
        Gamepad g = playerIdx < pads.Count ? pads[playerIdx] : (totalHumans == 1 ? Gamepad.current : null);
        if (g != null && (g.leftStick.y.ReadValue() < -0.55f || g.dpad.down.isPressed)) return true;
        var k = Keyboard.current;
        if (k != null && totalHumans <= 1 && playerIdx == 0 && (k.sKey.isPressed || k.downArrowKey.isPressed)) return true;
#endif
        return false;
    }

    public static bool CameraPressedFor(int playerIdx, int totalHumans) => false;

    public static bool LookBackHeldFor(int playerIdx, int totalHumans)
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        var pads = Gamepad.all;
        Gamepad g = playerIdx < pads.Count ? pads[playerIdx] : (totalHumans == 1 ? Gamepad.current : null);
        bool gHeld = g != null && (g.rightShoulder.isPressed || g.dpad.up.isPressed); // RB / D-Pad fel = hátranézés
        if (k == null) return gHeld;
        if (playerIdx == 0) return k.cKey.isPressed || gHeld;
        if (playerIdx == 1) return k.periodKey.isPressed || gHeld;
        if (playerIdx == 2) return k.pKey.isPressed || gHeld;
        if (playerIdx == 3) return k.numpadPlusKey.isPressed || k.insertKey.isPressed || gHeld;
        return gHeld;
#else
        return playerIdx == 0 && Input.GetKey(KeyCode.C);
#endif
    }

    public static bool RespawnPressedFor(int playerIdx, int totalHumans)
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        var pads = Gamepad.all;
        Gamepad g = playerIdx < pads.Count ? pads[playerIdx] : (totalHumans == 1 ? Gamepad.current : null);
        bool gPress = g != null && g.buttonNorth.wasPressedThisFrame;
        if (k == null) return gPress;
        if (playerIdx == 0) return k.rKey.wasPressedThisFrame || gPress;
        if (playerIdx == 1) return k.commaKey.wasPressedThisFrame || gPress;
        if (playerIdx == 2) return k.nKey.wasPressedThisFrame || gPress;
        if (playerIdx == 3) return k.numpadMinusKey.wasPressedThisFrame || k.deleteKey.wasPressedThisFrame || gPress;
        return gPress;
#else
        return playerIdx == 0 && Input.GetKeyDown(KeyCode.R);
#endif
    }

    public static bool RestartPressed
    {
        get
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame)) return true;
            var pads = Gamepad.all;
            for (int i = 0; i < pads.Count; i++)
                if (pads[i].startButton.wasPressedThisFrame) return true;
            return false;
#else
            return Input.GetKeyDown(KeyCode.Return);
#endif
        }
    }

    public static bool MinimapPressed
    {
        get
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            return k != null && k.mKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.M);
#endif
        }
    }

    public static bool PausePressed
    {
        get
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k != null && k.escapeKey.wasPressedThisFrame) return true;
            var pads = Gamepad.all;
            for (int i = 0; i < pads.Count; i++)
                if (pads[i].selectButton.wasPressedThisFrame) return true;
            return false;
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }
    }
}
