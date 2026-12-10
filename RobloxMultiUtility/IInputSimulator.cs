namespace RobloxMultiUtility
{
    public interface IInputSimulator
    {
        void SendMouseClick();
        void SendSpaceJump();
        void KeyDown(char keyChar);
        void KeyUp(char keyChar);
    }
}