using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
#endif

namespace SekiroLike.Player
{
    // PlayerInputHandler isolates input reads so the prototype can move to Input Actions later.
    [DefaultExecutionOrder(-100)]
    public class PlayerInputHandler : MonoBehaviour
    {
        public Vector2 Move { get; private set; }
        public Vector2 Look { get; private set; }
        public bool SprintHeld { get; private set; }
        public bool DodgePressed { get; private set; }
        public bool JumpHeld { get; private set; }
        public bool JumpPressed { get; private set; }
        public bool AttackPressed { get; private set; }
        public bool BlockHeld { get; private set; }
        public bool BlockPressed { get; private set; }
        public bool LockOnPressed { get; private set; }
        public bool SwitchTargetPressed { get; private set; }
        public bool GrapplePressed { get; private set; }
        public bool InteractPressed { get; private set; }
        public bool UseItemPressed { get; private set; }
        public bool NextItemPressed { get; private set; }
        public bool CombatArtPressed { get; private set; }
        public bool CycleSkillPressed { get; private set; }
        public bool UnlockSkillPressed { get; private set; }
        public bool CycleWeaponPressed { get; private set; }

        void Update()
        {
            // Update clears and recomputes one-frame button flags every frame through the device read methods below.
            // Update samples every supported device once per frame and merges their button states.
            Look = Vector2.zero;
            DodgePressed = false;
            AttackPressed = BlockHeld = BlockPressed = false;
            ReadKeyboardMouse();
            ReadGamepad();
        }

        void ReadKeyboardMouse()
        {
            // ReadKeyboardMouse has no parameters because it reads Unity's current Keyboard and Mouse singletons.
            // Keyboard and mouse are the default bindings used by the prototype scene.
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;

            Vector2 move = Vector2.zero;
            if (keyboard != null)
            {
                move.x = ReadKey(keyboard.dKey) - ReadKey(keyboard.aKey);
                move.y = ReadKey(keyboard.wKey) - ReadKey(keyboard.sKey);
                SprintHeld = keyboard.leftShiftKey.isPressed;
                DodgePressed = keyboard.leftCtrlKey.wasPressedThisFrame;
                JumpHeld = keyboard.spaceKey.isPressed;
                JumpPressed = keyboard.spaceKey.wasPressedThisFrame;
                AttackPressed = keyboard.jKey.wasPressedThisFrame;
                BlockHeld = keyboard.kKey.isPressed;
                BlockPressed = keyboard.kKey.wasPressedThisFrame;
                LockOnPressed = keyboard.qKey.wasPressedThisFrame;
                SwitchTargetPressed = keyboard.tabKey.wasPressedThisFrame;
                GrapplePressed = keyboard.eKey.wasPressedThisFrame;
                InteractPressed = keyboard.fKey.wasPressedThisFrame;
                UseItemPressed = keyboard.uKey.wasPressedThisFrame;
                NextItemPressed = keyboard.zKey.wasPressedThisFrame;
                CombatArtPressed = keyboard.rKey.wasPressedThisFrame;
                CycleSkillPressed = keyboard.oKey.wasPressedThisFrame;
                UnlockSkillPressed = keyboard.pKey.wasPressedThisFrame;
                CycleWeaponPressed = keyboard.cKey.wasPressedThisFrame;
            }

            if (mouse != null)
            {
                Look = mouse.delta.ReadValue();
                AttackPressed |= mouse.leftButton.wasPressedThisFrame;
                BlockHeld |= mouse.rightButton.isPressed;
                BlockPressed |= mouse.rightButton.wasPressedThisFrame;
            }

            // ClampMagnitude keeps diagonal WASD movement from becoming faster than straight movement.
            Move = Vector2.ClampMagnitude(move, 1f);
#else
            Move = Vector2.zero;
            Look = Vector2.zero;
            SprintHeld = false;
            JumpHeld = false;
            JumpPressed = false;
            AttackPressed = false;
            BlockHeld = false;
            BlockPressed = false;
            LockOnPressed = false;
            SwitchTargetPressed = false;
            GrapplePressed = false;
            InteractPressed = false;
            UseItemPressed = false;
            NextItemPressed = false;
            CombatArtPressed = false;
            CycleSkillPressed = false;
            UnlockSkillPressed = false;
            CycleWeaponPressed = false;
#endif
        }

        void ReadGamepad()
        {
            // ReadGamepad adds controller values on top of keyboard values so either device can drive the same frame.
            // Gamepad input is additive so keyboard and controller can both be used during testing.
#if ENABLE_INPUT_SYSTEM
            Gamepad gamepad = Gamepad.current;
            if (gamepad == null)
            {
                return;
            }

            Move = Vector2.ClampMagnitude(Move + gamepad.leftStick.ReadValue(), 1f);
            // The multiplier converts small analog-stick look values into a mouse-like pixel delta range.
            Look += gamepad.rightStick.ReadValue() * 12f;
            SprintHeld |= gamepad.leftStickButton.isPressed;
            DodgePressed |= gamepad.buttonEast.wasPressedThisFrame;
            JumpHeld |= gamepad.buttonSouth.isPressed;
            JumpPressed |= gamepad.buttonSouth.wasPressedThisFrame;
            AttackPressed |= gamepad.rightTrigger.wasPressedThisFrame;
            BlockHeld |= gamepad.leftTrigger.isPressed;
            BlockPressed |= gamepad.leftTrigger.wasPressedThisFrame;
            LockOnPressed |= gamepad.rightStickButton.wasPressedThisFrame;
            SwitchTargetPressed |= gamepad.rightShoulder.wasPressedThisFrame;
            GrapplePressed |= gamepad.buttonWest.wasPressedThisFrame;
            InteractPressed |= gamepad.buttonNorth.wasPressedThisFrame;
            UseItemPressed |= gamepad.dpad.up.wasPressedThisFrame;
            NextItemPressed |= gamepad.dpad.right.wasPressedThisFrame;
            CombatArtPressed |= gamepad.leftShoulder.wasPressedThisFrame;
            CycleSkillPressed |= gamepad.dpad.left.wasPressedThisFrame;
            UnlockSkillPressed |= gamepad.selectButton.wasPressedThisFrame;
            CycleWeaponPressed |= gamepad.dpad.down.wasPressedThisFrame;
#endif
        }

#if ENABLE_INPUT_SYSTEM
        static float ReadKey(KeyControl key)
        {
            // key is an optional Input System control; returning 1 or 0 lets callers build digital axes by subtraction.
            // ReadKey keeps keyboard axis composition compact and null-safe.
            return key != null && key.isPressed ? 1f : 0f;
        }
#endif
    }
}
