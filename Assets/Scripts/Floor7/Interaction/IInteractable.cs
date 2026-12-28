namespace SeventhFloor
{
    /// <summary>Benda yang bisa dipakai pemain dengan tombol E.</summary>
    public interface IInteractable
    {
        string Prompt { get; }
        bool CanInteract { get; }
        void Interact();
    }
}
