using Common;
using System;
using UnityEngine;

namespace qp {
    public class MBZGPOrder : MBZOrder {

        public enum GP {
            BOARD_BG,
            BOARD_CELLS,
            BOARD_ANIMS,
            TOUTURIAL,
            ON_TOTRIAL,
            POPUPS,
            GIFT_POPUP      // opens over other popups (the win popup's new-friend gift)
        }

        public override Type GetEnumType() {
            return typeof(GP);
        }
    }
}

