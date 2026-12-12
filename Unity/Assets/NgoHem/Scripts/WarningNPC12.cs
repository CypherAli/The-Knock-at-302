using UnityEngine;
public class WarningNPC12:MonoBehaviour {
    public void Speak(AlleyGame game){
        var actor=GetComponentInParent<NPCActor12>();
        if(actor)actor.Speak();
        var story=game.guard;
        string line=story&&story.Complete?"Đêm nay yên rồi. Cháu nghỉ một lát đi.":
            story&&story.Collected?"Cháu nghe thấy tiếng chân đấy chứ? Về phòng trực ngay đi.":
            story&&story.Recorded?"Cháu nhìn sát chân cửa 302 ấy. Có cái gì kéo lê từ trong ra.":
            "Đêm nào bà cũng nghe tiếng gõ ở tầng ba. Cháu xem lại camera số bốn đi.";
        game.Notify("Bà cụ   “"+line+"”",5);
    }
}
