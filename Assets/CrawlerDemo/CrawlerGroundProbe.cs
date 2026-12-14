using UnityEngine;
namespace WoARobotics {
 // Added only to the five parts whose original GroundContact ends an episode.
 public sealed class CrawlerGroundProbe : MonoBehaviour {
  public CrawlerEpisodeController Owner;
  void OnCollisionEnter(Collision collision){if(Owner&&collision.transform.CompareTag("ground"))Owner.GroundFailure(name);}
 }
}