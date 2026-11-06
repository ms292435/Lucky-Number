namespace LuckyNumber
{
    public static class NumberUtils
    {
        const int PrefixSize = 1001;
        static int[] primeCountPrefix;

        public static bool IsPrime(int n)
        {
            if (n < 2) return false;
            if (n % 2 == 0) return n == 2;
            for (int i = 3; i * i <= n; i += 2)
                if (n % i == 0) return false;
            return true;
        }

        /// <summary>Nombre de nombres premiers entre 1 et n inclus (137 pour 777).</summary>
        public static int CountPrimesUpTo(int n)
        {
            if (n < 2) return 0;
            if (n >= PrefixSize)
            {
                int c = 0;
                for (int i = 2; i <= n; i++) if (IsPrime(i)) c++;
                return c;
            }

            if (primeCountPrefix == null)
            {
                primeCountPrefix = new int[PrefixSize];
                for (int i = 1; i < PrefixSize; i++)
                    primeCountPrefix[i] = primeCountPrefix[i - 1] + (IsPrime(i) ? 1 : 0);
            }
            return primeCountPrefix[n];
        }
    }
}
