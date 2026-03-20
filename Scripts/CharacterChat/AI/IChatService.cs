using System.Collections.Generic;
using Cysharp.Threading.Tasks;


public interface IChatService
{
    UniTask<string> SendChatAsync(List<Message> history, string systemPrompt);
    void Initialize();
}
