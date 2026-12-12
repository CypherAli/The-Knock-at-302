using UnityEngine;
using System.Collections.Generic;

// Bản 12b: nếp gấp quần áo ĐỘNG theo góc khớp (corrective blendshape / "wrinkle shape").
// Vải thật: khuỷu gập -> vải dồn ở lòng khuỷu thành 3-4 nếp ngang; gối gập -> dồn sau khoeo; ngồi -> nếp chéo ở bẹn.
// Mô phỏng vải thật tốn hàng nghìn phép tính/khung; ở đây chỉ đo 6 góc khớp và đặt 6 trọng số blendshape
// (GPU làm phần còn lại khi skin) -> gần như miễn phí, không tạo rác bộ nhớ.
// Cách đo góc: lấy hướng đoạn xương con (vd. cẳng tay) ở dáng gốc, tính trong hệ toạ độ xương cha (bắp tay);
// mỗi khung so hướng hiện tại với hướng gốc đó -> góc gập, không phụ thuộc trục xương của từng file FBX.
[DefaultExecutionOrder(210)]
public class ClothFolds12 : MonoBehaviour {
    [System.Serializable] public class Fold {
        public string label, meshName, shapeName;
        public HumanBodyBones parent, joint, child;
        public float startDeg = 15f, fullDeg = 110f;      // góc bắt đầu thấy nếp / góc nếp sâu nhất
        [System.NonSerialized] public Transform tp, tj, tc; [System.NonSerialized] public Vector3 restLocalDir;
        [System.NonSerialized] public List<SkinnedMeshRenderer> renderers = new List<SkinnedMeshRenderer>();
        [System.NonSerialized] public List<int> indices = new List<int>(); [System.NonSerialized] public float weight;
    }
    public List<Fold> folds = new List<Fold>();
    [Tooltip("Tốc độ nếp hình thành/duỗi ra (1/s). Vải dày (gabardine) ~6-8.")] public float response = 7f;
    Animator anim; bool ready;

    void Reset() { Defaults(); }
    void Defaults() {
        folds.Clear();
        folds.Add(new Fold { label = "Khuỷu trái", meshName = "Guard11_CoatSleeve_L", shapeName = "Fold_Elbow", parent = HumanBodyBones.LeftUpperArm, joint = HumanBodyBones.LeftLowerArm, child = HumanBodyBones.LeftHand, startDeg = 20, fullDeg = 120 });
        folds.Add(new Fold { label = "Khuỷu phải", meshName = "Guard11_CoatSleeve_R", shapeName = "Fold_Elbow", parent = HumanBodyBones.RightUpperArm, joint = HumanBodyBones.RightLowerArm, child = HumanBodyBones.RightHand, startDeg = 20, fullDeg = 120 });
        folds.Add(new Fold { label = "Gối trái", meshName = "Guard11_WideTrousers", shapeName = "Fold_Knee_L", parent = HumanBodyBones.LeftUpperLeg, joint = HumanBodyBones.LeftLowerLeg, child = HumanBodyBones.LeftFoot, startDeg = 15, fullDeg = 100 });
        folds.Add(new Fold { label = "Gối phải", meshName = "Guard11_WideTrousers", shapeName = "Fold_Knee_R", parent = HumanBodyBones.RightUpperLeg, joint = HumanBodyBones.RightLowerLeg, child = HumanBodyBones.RightFoot, startDeg = 15, fullDeg = 100 });
        folds.Add(new Fold { label = "Háng trái", meshName = "Guard11_WideTrousers", shapeName = "Fold_Hip_L", parent = HumanBodyBones.Hips, joint = HumanBodyBones.LeftUpperLeg, child = HumanBodyBones.LeftLowerLeg, startDeg = 20, fullDeg = 90 });
        folds.Add(new Fold { label = "Háng phải", meshName = "Guard11_WideTrousers", shapeName = "Fold_Hip_R", parent = HumanBodyBones.Hips, joint = HumanBodyBones.RightUpperLeg, child = HumanBodyBones.RightLowerLeg, startDeg = 20, fullDeg = 90 });
    }

    void Start() {
        // Start chạy trước lần cập nhật Animator đầu tiên -> xương còn ở dáng gốc của FBX (tay buông, chân thẳng)
        anim = GetComponent<Animator>(); if (!anim) anim = GetComponentInChildren<Animator>();
        if (!anim || !anim.isHuman) { enabled = false; return; }
        if (folds.Count == 0) Defaults();
        var all = GetComponentsInChildren<SkinnedMeshRenderer>(true);
        foreach (var f in folds) {
            f.tp = anim.GetBoneTransform(f.parent); f.tj = anim.GetBoneTransform(f.joint); f.tc = anim.GetBoneTransform(f.child);
            if (!f.tp || !f.tj || !f.tc) continue;
            f.restLocalDir = f.tp.InverseTransformDirection(f.tc.position - f.tj.position).normalized;
            foreach (var r in all) {                     // gồm cả bản tay áo góc nhìn thứ nhất ("View / Guard11_CoatSleeve_L")
                if (!r.sharedMesh || !r.name.EndsWith(f.meshName)) continue;
                int i = r.sharedMesh.GetBlendShapeIndex(f.shapeName);
                if (i < 0) for (int j=0; j<r.sharedMesh.blendShapeCount; j++)
                    if (r.sharedMesh.GetBlendShapeName(j).EndsWith("." + f.shapeName)) { i=j; break; }
                if (i < 0) continue;
                f.renderers.Add(r); f.indices.Add(i);
            }
        }
        ready = true;
    }

    void LateUpdate() {
        if (!ready) return; float k = 1f - Mathf.Exp(-response * Time.deltaTime);
        for (int n = 0; n < folds.Count; n++) {
            var f = folds[n]; if (f.renderers.Count == 0) continue;
            Vector3 now = f.tc.position - f.tj.position; if (now.sqrMagnitude < 1e-8f) continue;
            float flex = Vector3.Angle(f.tp.TransformDirection(f.restLocalDir), now);
            float target = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(f.startDeg, f.fullDeg, flex));
            f.weight = Mathf.Lerp(f.weight, target, k);
            float w100 = f.weight * 100f;
            for (int i = 0; i < f.renderers.Count; i++) { var r = f.renderers[i]; if (r) r.SetBlendShapeWeight(f.indices[i], w100); }
        }
    }
    public float WeightOf(string label) { foreach (var f in folds) if (f.label == label) return f.weight; return 0; }
}

