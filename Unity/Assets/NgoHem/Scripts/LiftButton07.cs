using UnityEngine;
public class LiftButton07:MonoBehaviour {
 public Lift07 lift;public int floor;public bool cabin;
 public string Hint=>cabin?"[E] Thang máy — "+(floor==8?"sân thượng":"tầng "+(floor+1)):"[E] Gọi thang máy";
 public void Use(AlleyGame game){if(!lift)return;lift.Request(floor);if(game)game.Notify(cabin?"Đã chọn "+(floor==8?"sân thượng":"tầng "+(floor+1)):"Đã gọi thang máy.",2);}
}
