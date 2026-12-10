using UnityEngine;
using System.Collections;

public class PlayerInteractorPro : MonoBehaviour
{
    public float reach = 3.6f;
    public Transform holdPoint;
    public Camera playerCamera;

    enum HoldType { None, Chicken, Bucket, Trash }
    HoldType holdType = HoldType.None;
    PlayerControllerPro view;

    ChickenPro heldChicken;
    BucketPro heldBucket;
    TrashBinPro heldTrash;
    GameObject heldObject;

    Transform bucketOriginalParent;
    Vector3 bucketOriginalLocalPos;
    Quaternion bucketOriginalLocalRot;
    Vector3 bucketOriginalScale = Vector3.one;

    Vector3 trashOriginalScale = Vector3.one;

    void Awake()
    {
        view = GetComponent<PlayerControllerPro>();
    }

    void Update()
    {
        if (Time.timeScale <= 0f)
        {
            GameUIPro.Instance?.SetPrompt("");
            return;
        }

        // The face view exists only to look at yourself, so no aiming or grabbing there.
        if (view != null && view.IsFaceView)
        {
            GameUIPro.Instance?.SetPrompt("");
            return;
        }

        UpdatePrompt();

        if (Input.GetKeyDown(KeyCode.E) || Input.GetMouseButtonDown(0))
            HandleInteract();
    }

    bool TryRay(out RaycastHit hit)
    {
        Camera cam = playerCamera != null ? playerCamera : Camera.main;
        Ray ray = cam != null
            ? new Ray(cam.transform.position, cam.transform.forward)
            : new Ray(transform.position, transform.forward);
        float maxDistance = reach + (view != null && view.IsThirdPerson ? 2.3f : 0f);
        return Physics.Raycast(ray, out hit, maxDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
    }

    void UpdatePrompt()
    {
        if (!TryRay(out RaycastHit hit)) { GameUIPro.Instance?.SetPrompt(""); return; }

        if (holdType == HoldType.None)
        {
            ChickenPro chicken = hit.collider.GetComponentInParent<ChickenPro>();
            if (chicken != null && chicken.Stage != ChickenStagePro.Frying && chicken.Stage != ChickenStagePro.InBucket)
            {
                GameUIPro.Instance?.SetPrompt(chicken.IsDirty
                    ? "Press E to pick up dirty chicken — throw it in the trash"
                    : "Press E to pick up " + StageName(chicken.Stage) + " Chicken");
                return;
            }

            BucketPro bucket = hit.collider.GetComponentInParent<BucketPro>();
            if (bucket != null)
            {
                GameUIPro.Instance?.SetPrompt(bucket.IsReady
                    ? "Press E to pick up the completed bucket"
                    : "Press E to pick up bucket (" + bucket.Count + "/4 pieces)");
                return;
            }

            TrashBinPro trash = hit.collider.GetComponentInParent<TrashBinPro>();
            if (trash != null)
            {
                GameUIPro.Instance?.SetPrompt("Press E to pick up the trash bin");
                return;
            }

            CookingStationPro station = hit.collider.GetComponentInParent<CookingStationPro>();
            if (station != null)
            {
                GameUIPro.Instance?.SetPrompt(station.kind == StationKindPro.Trash
                    ? "TRASH BIN — bring a chicken here"
                    : station.displayName + " — bring a chicken here");
                return;
            }
        }
        else if (holdType == HoldType.Chicken)
        {
            CookingStationPro station = hit.collider.GetComponentInParent<CookingStationPro>();
            if (station == null) station = FindNearbyStation(StationKindPro.Trash, 2.2f);

            if (heldChicken != null && heldChicken.IsDirty)
            {
                GameUIPro.Instance?.SetPrompt(station != null && station.kind == StationKindPro.Trash
                    ? "Press E to throw dirty chicken in the trash"
                    : "Dirty chicken — take it to the trash bin");
                return;
            }

            BucketPro bucket = hit.collider.GetComponentInParent<BucketPro>();
            if (bucket != null)
            {
                GameUIPro.Instance?.SetPrompt("Press E to place chicken in the bucket");
                return;
            }

            if (station != null)
            {
                GameUIPro.Instance?.SetPrompt(station.kind == StationKindPro.Trash
                    ? "Press E to throw the chicken in the trash"
                    : "Press E to use " + station.displayName);
                return;
            }

            GameUIPro.Instance?.SetPrompt("Press E to drop the chicken");
            return;
        }
        else if (holdType == HoldType.Bucket)
        {
            CustomerPro customer = hit.collider.GetComponentInParent<CustomerPro>();
            if (customer != null)
            {
                GameUIPro.Instance?.SetPrompt("Press E to serve the customer");
                return;
            }
            GameUIPro.Instance?.SetPrompt("Press E to throw the bucket — aim at the customer to serve");
            return;
        }
        else if (holdType == HoldType.Trash)
        {
            GameUIPro.Instance?.SetPrompt("Press E or Left Click to throw the trash bin");
            return;
        }

        GameUIPro.Instance?.SetPrompt("");
    }

    void HandleInteract()
    {
        bool hasHit = TryRay(out RaycastHit hit);

        if (holdType == HoldType.None)
        {
            if (!hasHit) return;

            BucketPro bucket = hit.collider.GetComponentInParent<BucketPro>();
            if (bucket != null)
            {
                PickUpBucket(bucket);
                return;
            }

            TrashBinPro trash = hit.collider.GetComponentInParent<TrashBinPro>();
            if (trash != null)
            {
                PickUpTrash(trash);
                return;
            }

            ChickenPro chicken = hit.collider.GetComponentInParent<ChickenPro>();
            if (chicken != null && chicken.Stage != ChickenStagePro.Frying && chicken.Stage != ChickenStagePro.InBucket)
                PickUpChicken(chicken);
            return;
        }

        if (holdType == HoldType.Chicken)
        {
            if (!hasHit) { DropChickenToFloor(); return; }

            BucketPro bucket = hit.collider.GetComponentInParent<BucketPro>();
            if (bucket != null)
            {
                if (bucket.TryAddChicken(heldChicken, out string msg))
                {
                    GameManagerPro.Instance?.Notify(msg);
                    heldChicken = null;
                    ClearHeld();
                }
                else
                {
                    GameManagerPro.Instance?.Notify(msg);
                }
                return;
            }

            CookingStationPro station = hit.collider.GetComponentInParent<CookingStationPro>();
            if (station == null) station = FindNearbyStation(StationKindPro.Trash, 2.2f);
            if (station != null)
            {
                if (station.ReceiveChicken(heldChicken, out string msg))
                {
                    GameManagerPro.Instance?.Notify(msg);
                    AudioPro.Play(AudioPro.Sfx.Place);
                    if (station.kind == StationKindPro.Trash)
                    {
                        heldChicken = null;
                        heldObject = null;
                    }
                    ClearHeld();
                }
                else
                {
                    GameManagerPro.Instance?.Notify(msg);
                }
                return;
            }

            DropChickenToFloor();
            return;
        }

        if (holdType == HoldType.Bucket)
        {
            CustomerPro customer = hasHit ? hit.collider.GetComponentInParent<CustomerPro>() : null;
            if (customer != null)
            {
                if (GameManagerPro.Instance != null && GameManagerPro.Instance.TryServeBucket())
                {
                    ReturnBucketHome();
                    AudioPro.Play(AudioPro.Sfx.Place);
                }
                return;
            }
            DropBucketToFloor();
            return;
        }

        if (holdType == HoldType.Trash)
        {
            ThrowTrash();
        }
    }

    void PickUpChicken(ChickenPro chicken)
    {
        holdType = HoldType.Chicken;
        heldChicken = chicken;
        heldObject = chicken.gameObject;
        chicken.SetHeld(true);
        chicken.transform.SetParent(holdPoint, false);
        chicken.transform.localPosition = new Vector3(0.18f, -0.12f, 0.55f);
        chicken.transform.localRotation = Quaternion.Euler(-10f, 160f, 0f);
        AudioPro.Play(AudioPro.Sfx.Pickup);
    }

    void PickUpBucket(BucketPro bucket)
    {
        holdType = HoldType.Bucket;
        heldBucket = bucket;
        heldObject = bucket.gameObject;
        bucketOriginalParent = bucket.transform.parent;
        bucketOriginalLocalPos = bucket.transform.localPosition;
        bucketOriginalLocalRot = bucket.transform.localRotation;
        bucketOriginalScale = bucket.transform.localScale;

        foreach (Collider c in bucket.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        bucket.transform.SetParent(holdPoint, false);
        bucket.transform.localPosition = new Vector3(0.18f, -0.12f, 0.55f);
        bucket.transform.localRotation = Quaternion.Euler(-10f, 160f, 0f);
        bucket.transform.localScale = bucketOriginalScale * 0.55f;
        AudioPro.Play(AudioPro.Sfx.Pickup);
        GameManagerPro.Instance?.Notify("Bucket picked up. Serve it to the customer!");
    }

    void PickUpTrash(TrashBinPro trash)
    {
        holdType = HoldType.Trash;
        heldTrash = trash;
        heldObject = trash.gameObject;
        trashOriginalScale = trash.transform.lossyScale;

        foreach (Collider c in trash.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        trash.transform.SetParent(holdPoint, false);
        trash.transform.localPosition = new Vector3(0.3f, -0.8f, 0.8f);
        trash.transform.localRotation = Quaternion.Euler(-10f, 160f, 0f);
        trash.transform.localScale = trashOriginalScale * 0.5f;
        AudioPro.Play(AudioPro.Sfx.Pickup);
        GameManagerPro.Instance?.Notify("Trash bin picked up. Press E to place it.");
    }

    void ThrowTrash()
    {
        if (heldTrash == null) return;

        TrashBinPro trash = heldTrash;
        heldTrash = null;
        heldObject = null;
        holdType = HoldType.None;
        GameUIPro.Instance?.SetPrompt("");
        StartCoroutine(ThrowTrashRoutine(trash));
    }

    IEnumerator ThrowTrashRoutine(TrashBinPro trash)
    {
        Transform t = trash.transform;
        t.SetParent(null, true);

        Vector3 start = t.position;
        Vector3 dir = transform.forward;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f) dir = Vector3.forward;
        dir.Normalize();

        Vector3 target = start + dir * 3f;
        if (Physics.Raycast(target + Vector3.up * 2f, Vector3.down, out RaycastHit floorHit, 8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            target.y = floorHit.point.y;
        else
            target.y = Mathf.Max(0f, start.y);

        Quaternion startRot = t.rotation;
        float finalYaw = t.eulerAngles.y + Random.Range(-35f, 35f);
        Quaternion endRot = Quaternion.Euler(0f, finalYaw, 0f);
        Vector3 startScale = t.localScale;

        AudioPro.Play(AudioPro.Sfx.Bucket);
        GameManagerPro.Instance?.Notify("Trash bin thrown!");

        const float duration = 0.55f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float k = Mathf.Clamp01(elapsed / duration);
            Vector3 p = Vector3.Lerp(start, target, k);
            p.y += Mathf.Sin(k * Mathf.PI) * 1.2f;
            t.position = p;
            t.rotation = Quaternion.Slerp(startRot, endRot, k);
            t.localScale = Vector3.Lerp(startScale, trashOriginalScale, k);
            yield return null;
        }

        t.position = target;
        t.rotation = endRot;
        t.localScale = trashOriginalScale;
        foreach (Collider c in trash.GetComponentsInChildren<Collider>(true)) c.enabled = true;
        AudioPro.Play(AudioPro.Sfx.Place);
    }

    void ReturnBucketHome()
    {
        if (heldBucket == null) return;
        BucketPro bucket = heldBucket;
        bucket.transform.SetParent(bucketOriginalParent, false);
        bucket.transform.localPosition = bucketOriginalLocalPos;
        bucket.transform.localRotation = bucketOriginalLocalRot;
        bucket.transform.localScale = bucketOriginalScale;
        foreach (Collider c in bucket.GetComponentsInChildren<Collider>(true)) c.enabled = true;
        ClearHeld();
    }

    void DropBucketToFloor()
    {
        if (heldBucket == null) return;

        BucketPro bucket = heldBucket;
        Vector3 pos = transform.position + transform.forward * 0.9f;
        if (Physics.Raycast(pos + Vector3.up * 1.5f, Vector3.down, out RaycastHit floorHit, 5f))
            pos.y = floorHit.point.y + 0.02f;

        bucket.transform.SetParent(null, true);
        bucket.transform.position = pos;
        bucket.transform.rotation = Quaternion.identity;
        bucket.transform.localScale = bucketOriginalScale;
        foreach (Collider c in bucket.GetComponentsInChildren<Collider>(true)) c.enabled = true;
        AudioPro.Play(AudioPro.Sfx.Place);
        AudioPro.Play(AudioPro.Sfx.Bucket);
        ClearHeld();
    }

    void DropChickenToFloor()
    {
        if (heldChicken == null) return;

        Vector3 pos = transform.position + transform.forward * 0.9f;
        if (Physics.Raycast(pos + Vector3.up * 1.5f, Vector3.down, out RaycastHit floorHit, 5f))
            pos.y = floorHit.point.y + 0.12f;

        heldChicken.transform.SetParent(null, true);
        heldChicken.transform.position = pos;
        heldChicken.SetHeld(false);
        if (pos.y <= 0.25f) heldChicken.SetDirty();
        AudioPro.Play(AudioPro.Sfx.Place);
        ClearHeld();
    }

    void ClearHeld()
    {
        if (heldChicken != null) heldChicken.SetHeld(false);
        if (heldBucket != null)
        {
            heldBucket.transform.localScale = bucketOriginalScale;
            foreach (Collider c in heldBucket.GetComponentsInChildren<Collider>(true)) c.enabled = true;
        }
        if (heldTrash != null)
        {
            heldTrash.transform.localScale = trashOriginalScale;
            foreach (Collider c in heldTrash.GetComponentsInChildren<Collider>(true)) c.enabled = true;
        }
        holdType = HoldType.None;
        heldChicken = null;
        heldBucket = null;
        heldTrash = null;
        heldObject = null;
        GameUIPro.Instance?.SetPrompt("");
    }

    // Aim assist for the trash bin: makes it forgiving when the player is
    // standing right next to it but the ray hits the floor or the bin's lid.
    CookingStationPro FindNearbyStation(StationKindPro kind, float maxDistance)
    {
        CookingStationPro best = null;
        float bestDistance = maxDistance;
        CookingStationPro[] all = FindObjectsByType<CookingStationPro>(FindObjectsSortMode.None);
        foreach (CookingStationPro station in all)
        {
            if (station == null || station.kind != kind) continue;
            Vector3 to = station.transform.position - transform.position;
            to.y = 0f;
            float distance = to.magnitude;
            if (distance > bestDistance || distance < 0.001f) continue;
            if (Vector3.Dot(transform.forward, to / distance) < 0.45f) continue;
            bestDistance = distance;
            best = station;
        }
        return best;
    }

    static string StageName(ChickenStagePro stage)
    {
        return stage switch
        {
            ChickenStagePro.Raw => "Raw",
            ChickenStagePro.Floured => "Floured",
            ChickenStagePro.Mixture => "Wet Mixture",
            ChickenStagePro.Coated => "Coated",
            ChickenStagePro.Cooked => "Cooked",
            _ => ""
        };
    }
}
