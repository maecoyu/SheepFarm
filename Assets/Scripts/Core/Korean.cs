/// 받침에 맞는 조사 붙이기
public static class Korean
{
    /// With("각설탕", "이", "가") → "각설탕이" / With("우유", "이", "가") → "우유가"
    public static string With(string word, string afterConsonant, string afterVowel) => word + Pick(word, afterConsonant, afterVowel);

    /// 조사만. 이름을 따옴표로 감쌌을 때 씀
    public static string Pick(string word, string afterConsonant, string afterVowel)
    {
        char last = word[word.Length - 1];
        bool consonant = last >= '가' && last <= '힣' && (last - '가') % 28 != 0;
        return consonant ? afterConsonant : afterVowel;
    }
}
