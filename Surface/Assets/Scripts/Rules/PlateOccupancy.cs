using System.Collections.Generic;

namespace Switches
{
    /// <summary>
    /// Who is standing on a pressure plate. A body can touch the plate with several colliders, so each body is
    /// counted per collider, and the plate only empties when the last collider of the last body leaves.
    /// </summary>
    public class PlateOccupancy<TBody>
    {
        private readonly Dictionary<TBody, int> _contacts = new Dictionary<TBody, int>();

        public bool IsOccupied => _contacts.Count > 0;

        /// <summary>Records a collider of this body touching the plate. True if the plate was empty until now.</summary>
        public bool Enter(TBody body)
        {
            var wasEmpty = _contacts.Count == 0;
            _contacts.TryGetValue(body, out var count);
            _contacts[body] = count + 1;
            return wasEmpty;
        }

        /// <summary>Records a collider of this body leaving the plate. True if the plate is now empty.</summary>
        public bool Exit(TBody body)
        {
            if (!_contacts.TryGetValue(body, out var count)) return false;
            if (count > 1) _contacts[body] = count - 1;
            else _contacts.Remove(body);
            return _contacts.Count == 0;
        }
    }
}
