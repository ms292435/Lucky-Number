using UnityEngine;

namespace LuckyNumber
{
    /// <summary>Posé sur le corps physique d'un jeton : prévient la table au premier contact (son de pièce).</summary>
    public class TokenLanding : MonoBehaviour
    {
        internal TokenTable table;
        bool landed;

        void OnCollisionEnter2D(Collision2D collision)
        {
            if (landed || table == null) return;
            landed = true;
            table.OnTokenLanded();
        }
    }
}
