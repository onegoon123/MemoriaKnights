[System.Serializable]
public enum Role
{
    System,
    User,
    Assistant
}

[System.Serializable]
public class Message
{
    public Role Role;
    public string Content;

    public Message(Role role, string content)
    {
        Role = role;
        Content = content;
    }
}
