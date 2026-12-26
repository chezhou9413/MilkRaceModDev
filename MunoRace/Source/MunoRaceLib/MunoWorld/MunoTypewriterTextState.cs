using UnityEngine;

namespace MunoRaceLib.MunoWorld
{
    //驱动通讯文本逐字显示。
    public class MunoTypewriterTextState
    {
        private const float CharactersPerSecond = 28f;

        private string fullText = string.Empty;
        private float startTime;
        private bool completed;

#if RW_1_7
        //用整段文本预留高度，避免选项随打字过程移动。
        internal string FullText => fullText;
#endif

        //返回当前文本是否已经完整显示。
        public bool Completed => completed || VisibleCharacterCount() >= fullText.Length;

        //从头播放新的通讯文本。
        public void SetText(string text)
        {
            fullText = text ?? string.Empty;
            startTime = Time.realtimeSinceStartup;
            completed = fullText.Length == 0;
        }

        //立即显示完整文本。
        public void Complete()
        {
            completed = true;
        }

        //返回当前可见的文本片段。
        public string VisibleText()
        {
            if (completed || fullText.Length == 0)
            {
                return fullText;
            }

            int count = Mathf.Clamp(VisibleCharacterCount(), 0, fullText.Length);
            return fullText.Substring(0, count);
        }

        //计算已播放的字符数量。
        private int VisibleCharacterCount()
        {
            return Mathf.FloorToInt((Time.realtimeSinceStartup - startTime) * CharactersPerSecond);
        }
    }
}
