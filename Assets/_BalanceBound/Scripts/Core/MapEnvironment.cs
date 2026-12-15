using BalanceBound.Physics;
using BalanceBound.Player;
using UnityEngine;

namespace BalanceBound.Core
{
    public sealed class MapEnvironment : MonoBehaviour
    {
        public Sprite CurrentBackground { get; private set; }
        public void Apply(SeesawController plank, PlayerRig[] players)
        {
            var map = MapCatalog.Active;
            foreach (var root in gameObject.scene.GetRootGameObjects())
                if (root.TryGetComponent<MedievalBackdrop>(out var backdrop))
                {
                    var camera = Camera.main;
                    CurrentBackground = MapCatalog.Background(SessionSettings.ActiveMap);
                    backdrop.Configure(camera, CurrentBackground);
                    backdrop.GetComponent<SpriteRenderer>().color = SessionSettings.ActiveMap == 0 ? Color.white : new Color(0.85f,0.87f,0.92f);
                }
            var timber = plank.transform.Find("Iron-banded timber");
            if (timber != null)
            {
                var contact = plank.GetComponent<BoxCollider2D>();
                ArenaSurfaceArt.SetBeam(timber.GetComponent<SpriteRenderer>(), SessionSettings.ActiveMap, contact.size.x, contact.offset.y + contact.size.y * 0.5f);
            }
            if (plank.GetComponent<HingeJoint2D>().connectedBody != null)
            {
                var anchor = plank.GetComponent<HingeJoint2D>().connectedBody.transform;
                var stone = anchor.Find("Weathered stone support");
                if (stone != null) ArenaSurfaceArt.SetSupport(stone.GetComponent<SpriteRenderer>(), SessionSettings.ActiveMap, 1.8f);
                var floor = anchor.Find("Courtyard stonework");
                if (floor != null) floor.gameObject.SetActive(SessionSettings.ActiveMap == 0);
            }
            foreach (var player in players)
            {
                player.Body.gravityScale = map.Mechanic == MapMechanic.TidalCurrent ? 0.75f : 1;
                player.Body.linearDamping = map.Mechanic == MapMechanic.TidalCurrent ? 0.85f : 0.05f;
                player.Movement.SurfaceGrip = 1;
            }
        }
    }
}
