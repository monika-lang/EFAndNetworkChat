using System;
using System.Collections.Generic;
using System.Text;

namespace Server
{
    public class MutablePair<TKey, TValue>
    {
        public TKey Key { get; set; }
        public TValue Value { get; set; }

        public MutablePair(TKey key, TValue value)
        {
            Key = key;
            Value = value;
        }
    }
}
