using System;
using Common;
using UnityEngine;
using UnityEngine.UI;

namespace qp {

    /// <summary>
    /// A new Paw Friend (dog), given by the gift at the end of its Paw Friends bar.
    ///
    /// Nothing is saved: the player has a friend once their progress reaches its
    /// <see cref="SOPawFriends.Friend.UnlockAt"/>, so <see cref="Grant"/> only hands the reward
    /// back for the popup to show. Like a skin it can be put on right away — "Use" selects it.
    /// </summary>
    [Serializable]
    public class FriendReward : IReward {

        public SOPawFriend friend;

        public IReward Grant() => friend != null ? this : null;

        public GameObject Card => GiftsManagerConfig.Instance?.friendCard;

        // $Icon gets the dog's head
        public void Dress(GameObject card) {
            var icon = card.transform.RecursiveFindChild("$Icon")?.GetComponent<Image>();
            if (icon != null && friend != null && friend.BoostIcon != null) icon.sprite = friend.BoostIcon;
        }

        public bool IsUsable => true;

        public void Use() {
            if (friend != null) AppData.CharacterId.Value = friend.Id;
        }
    }
}
