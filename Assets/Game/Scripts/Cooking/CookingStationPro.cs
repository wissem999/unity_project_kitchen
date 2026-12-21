using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public enum StationKindPro
{
    FlourBowl,
    MixtureBowl,
    SeasonedFlourBowl,
    Fryer,
    Drainage,
    Trash
}

public class CookingStationPro : MonoBehaviour
{
    [Header("Station")]
    public StationKindPro kind;
    public string displayName = "Station";

    [Header("Fryer Only")]
    public Transform basket;
    public Transform basketDownPoint;
    public ParticleSystem oilBubbles;
    public ParticleSystem steam;
    public float frySeconds = 9f;

    [Header("Slots")]
    public Transform itemSlot;

    [Header("Effects")]
    public ParticleSystem successPuff;

    public bool IsBusy { get; private set; }
    public ChickenPro CurrentChicken { get; private set; }

    public bool CanAccept(ChickenPro chicken, out string message)
    {
        message = "";
        if (chicken == null) return false;

        if (kind == StationKindPro.Trash)
        {
            if (chicken.Stage == ChickenStagePro.InBucket)
            {
                message = "That chicken is part of an order.";
                return false;
            }
            message = chicken.IsDirty
                ? "Dirty chicken trashed. Fresh raw chicken restocked."
                : "Chicken trashed. Fresh raw chicken restocked.";
            return true;
        }

        if (chicken.IsDirty)
        {
            message = "That chicken is dirty — throw it in the trash.";
            return false;
        }

        if (IsBusy)
        {
            message = kind == StationKindPro.Fryer ? "The fryer is busy." : "This station is occupied.";
            return false;
        }

        switch (kind)
        {
            case StationKindPro.FlourBowl:
                if (chicken.Stage == ChickenStagePro.Raw) { message = "Flour coating completed!"; return true; }
                message = "That chicken does not need plain flour right now.";
                return false;

            case StationKindPro.MixtureBowl:
                if (chicken.Stage == ChickenStagePro.Floured) { message = "Ingredient mixture completed!"; return true; }
                message = "The chicken must be floured first.";
                return false;

            case StationKindPro.SeasonedFlourBowl:
                if (chicken.Stage == ChickenStagePro.Mixture) { message = "Final coating completed!"; return true; }
                message = "Dip the chicken in the ingredient mixture first.";
                return false;

            case StationKindPro.Fryer:
                if (chicken.Stage == ChickenStagePro.Coated) { message = "Cooking chicken..."; return true; }
                if (chicken.Stage == ChickenStagePro.Cooked) { message = "That chicken is already cooked."; return false; }
                message = "The fryer only accepts fully coated chicken.";
                return false;
        }
        return false;
    }

    public bool ReceiveChicken(ChickenPro chicken, out string message)
    {
        if (!CanAccept(chicken, out message)) return false;

        switch (kind)
        {
            case StationKindPro.FlourBowl:
                chicken.SetStage(ChickenStagePro.Floured);
                SnapToSlot(chicken);
                PlayPuff();
                AudioPro.Play(AudioPro.Sfx.Flour);
                return true;

            case StationKindPro.MixtureBowl:
                chicken.SetStage(ChickenStagePro.Mixture);
                SnapToSlot(chicken);
                PlayPuff();
                AudioPro.Play(AudioPro.Sfx.Dip);
                return true;

            case StationKindPro.SeasonedFlourBowl:
                chicken.SetStage(ChickenStagePro.Coated);
                SnapToSlot(chicken);
                PlayPuff();
                AudioPro.Play(AudioPro.Sfx.Flour);
                return true;

            case StationKindPro.Fryer:
                StartCoroutine(FryRoutine(chicken));
                return true;

            case StationKindPro.Trash:
                chicken.RespawnRawAtHome();
                return true;
        }
        return false;
    }

    void SnapToSlot(ChickenPro chicken)
    {
        float yaw = chicken.transform.eulerAngles.y;
        float slotY = kind == StationKindPro.Fryer ? 0.2f : 0.05f;
        chicken.SetParentAndLocal(itemSlot != null ? itemSlot : transform, new Vector3(0f, slotY, 0f));
        chicken.SetCollidersEnabled(true);
        chicken.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        CurrentChicken = chicken;
    }

    IEnumerator FryRoutine(ChickenPro chicken)
    {
        IsBusy = true;
        CurrentChicken = chicken;
        chicken.SetStage(ChickenStagePro.Frying);
        chicken.SetParentAndLocal(basket != null ? basket : transform, Vector3.zero);
        chicken.SetCollidersEnabled(false);

        GameManagerPro.Instance?.Notify("Cooking chicken...");
        AudioPro.StartSizzle();
        if (oilBubbles != null) oilBubbles.Play();
        if (steam != null) steam.Play();

        Vector3 basketStart = basket != null ? basket.localPosition : Vector3.zero;
        Vector3 basketEnd = basketDownPoint != null ? basketDownPoint.localPosition : basketStart + Vector3.down * 0.25f;

        float t = 0f;
        while (t < 0.6f)
        {
            t += Time.deltaTime;
            if (basket != null) basket.localPosition = Vector3.Lerp(basketStart, basketEnd, t / 0.6f);
            yield return null;
        }

        float fry = 0f;
        while (fry < frySeconds)
        {
            fry += Time.deltaTime;
            chicken.SetFryProgress(fry / frySeconds);
            if (basket != null) basket.localPosition = basketEnd + Vector3.up * Mathf.Sin(Time.time * 8f) * 0.006f;
            yield return null;
        }

        chicken.SetStage(ChickenStagePro.Cooked);
        chicken.SetFryProgress(1f);
        GameManagerPro.Instance?.PieceCooked();
        GameManagerPro.Instance?.Notify("Chicken perfectly cooked!");

        t = 0f;
        while (t < 0.6f)
        {
            t += Time.deltaTime;
            if (basket != null) basket.localPosition = Vector3.Lerp(basketEnd, basketStart, t / 0.6f);
            yield return null;
        }
        if (oilBubbles != null) oilBubbles.Stop();
        if (steam != null) steam.Stop();
        AudioPro.StopSizzle();

        chicken.SetParentAndLocal(itemSlot != null ? itemSlot : transform, new Vector3(0f, 0.2f, 0f));
        chicken.SetCollidersEnabled(true);
        CurrentChicken = null;
        IsBusy = false;
    }

    void PlayPuff()
    {
        if (successPuff != null) successPuff.Play();
    }
}
