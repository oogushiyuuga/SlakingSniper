using UnityEngine;

// Automatically attached to each kicked ball by KickingSniperGame.
public class KickingBallImpact : MonoBehaviour
{
    [HideInInspector] public KickingSniperGame game;

    void OnCollisionEnter(Collision collision)
    {
        if (game != null) game.ReportBallImpact(collision);
    }
}
