using System;
using BRIK.Domain.Common;

namespace BRIK.Domain.Entities
{
    /// <summary>Problem category (e.g. "Array"). Name uniqueness is a DB/Application rule.</summary>
    public class Tag : BaseEntity
    {
        public const int MaxNameLength = 50;

        protected Tag() { }   // EF6

        public string Name { get; private set; }

        public static Tag Create(string name, DateTime now)
        {
            return new Tag
            {
                Name = Guard.RequiredTrimmed(name, MaxNameLength, "Tag name"),
                CreatedAt = now
            };
        }

        public void Rename(string name)
        {
            Name = Guard.RequiredTrimmed(name, MaxNameLength, "Tag name");
        }
    }
}
