//using System;
//using System.Text;

//public class clsPasswordGenerator
//{
//    private string Key_Letters;
//    private string Key_Numbers;
//    private int Key_Chars;
//    private char[] LettersArray;
//    private char[] NumbersArray;

//    protected internal string KeyLetters
//    {
//        set { Key_Letters = value; }
//    }

//    protected internal string KeyNumbers
//    {
//        set { Key_Numbers = value; }
//    }

//    protected internal int KeyChars
//    {
//        set { Key_Chars = value; }
//    }

//    public string Generate()
//    {
//        var sb = new StringBuilder();
//        var rng = new Random();

//        LettersArray = Key_Letters.ToCharArray();
//        NumbersArray = Key_Numbers.ToCharArray();

//        for (int i_key = 1; i_key <= Key_Chars; i_key++)
//        {
//            double random1 = rng.NextDouble();
//            short arrIndex = -1;

//            if ((int)(random1 * 111) % 2 == 0)
//            {
//                // Pick a letter
//                while (arrIndex < 0)
//                    arrIndex = Convert.ToInt16(
//                        (LettersArray.GetUpperBound(0)) * random1);

//                string randomLetter = LettersArray[arrIndex].ToString();

//                if ((int)(arrIndex * random1 * 99) % 2 != 0)
//                    randomLetter = randomLetter.ToUpper();

//                sb.Append(randomLetter);
//            }
//            else
//            {
//                // Pick a number/symbol
//                while (arrIndex < 0)
//                    arrIndex = Convert.ToInt16(
//                        (NumbersArray.GetUpperBound(0)) * random1);

//                sb.Append(NumbersArray[arrIndex]);
//            }
//        }

//        return sb.ToString();
//    }
//}

using System;
using System.Collections.Generic;
using System.Security.Cryptography;

public class clsPasswordGenerator
{
    private string Key_Letters = "abcdefghijklmnopqrstuvwxyz";
    private string Key_Numbers = "0123456789";
    private string Key_Symbols = "!@#$%^&*()-_=+";
    private int Key_Chars = 8;

    protected internal string KeyLetters
    {
        set { Key_Letters = value; }
    }

    protected internal string KeyNumbers
    {
        set { Key_Numbers = value; }
    }

    /// <summary>
    /// Optional. Characters to draw the guaranteed "special character" from.
    /// Defaults to a sensible symbol set if never set.
    /// </summary>
    protected internal string KeySymbols
    {
        set { Key_Symbols = value; }
    }

    protected internal int KeyChars
    {
        set { Key_Chars = value; }
    }

    private static readonly RNGCryptoServiceProvider Rng = new RNGCryptoServiceProvider();

    /// <summary>
    /// Returns a cryptographically random index in [0, maxExclusive) with no modulo bias.
    /// </summary>
    private static int GetRandomIndex(int maxExclusive)
    {
        if (maxExclusive <= 0)
            throw new ArgumentException("maxExclusive must be greater than 0.");

        byte[] buffer = new byte[4];
        int result;
        int limit = int.MaxValue - (int.MaxValue % maxExclusive);

        do
        {
            Rng.GetBytes(buffer);
            result = BitConverter.ToInt32(buffer, 0) & int.MaxValue; // force non-negative
        } while (result >= limit);

        return result % maxExclusive;
    }

    private static char GetRandomChar(string source)
    {
        return source[GetRandomIndex(source.Length)];
    }

    public string Generate()
    {
        if (Key_Chars < 4)
            Key_Chars = 8; // too short to fit all required character classes - fall back to a safe default

        string lower = Key_Letters.ToLower();
        string upper = Key_Letters.ToUpper();

        // Guarantee one of each required category first
        var chars = new List<char>
        {
            GetRandomChar(upper),
            GetRandomChar(lower),
            GetRandomChar(Key_Numbers),
            GetRandomChar(Key_Symbols)
        };

        string combinedPool = lower + upper + Key_Numbers + Key_Symbols;

        for (int i = chars.Count; i < Key_Chars; i++)
        {
            chars.Add(GetRandomChar(combinedPool));
        }

        // Fisher-Yates shuffle so the 4 guaranteed characters aren't always in positions 0-3
        for (int i = chars.Count - 1; i > 0; i--)
        {
            int j = GetRandomIndex(i + 1);
            char temp = chars[i];
            chars[i] = chars[j];
            chars[j] = temp;
        }

        return new string(chars.ToArray());
    }
}