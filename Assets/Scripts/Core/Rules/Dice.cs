using System;

namespace Core.Rules
{
    public class Dice
    {
        private Random _random;

        public Dice(int seed)
        {
            _random = new Random(seed);
        }

        public int Roll()
        {
            return _random.Next(1, 7) + _random.Next(1, 7); // 2-12
        }
    }
}
