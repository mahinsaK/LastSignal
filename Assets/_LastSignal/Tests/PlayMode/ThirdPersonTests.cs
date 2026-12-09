using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace LastSignal.Tests
{
    public class ThirdPersonTests
    {
        GameSession session;
        Keyboard keyboard;
        [UnitySetUp] public IEnumerator Setup()
        {
            yield return SceneManager.LoadSceneAsync("Island"); yield return null;
            session=Object.FindAnyObjectByType<GameSession>();session.BeginPlay();yield return null;
        }
        [UnityTearDown] public IEnumerator Cleanup()
        {
            if(keyboard!=null)InputSystem.RemoveDevice(keyboard);
            Time.timeScale=1; yield return null;
        }
        [UnityTest] public IEnumerator CharacterVisible_CameraFollows_AndMovementUsesCameraHeading()
        {
            var player=session.Player;
            var visual=player.GetComponentInChildren<SurvivorVisual>();
            Assert.IsNotNull(visual,"A visible character must be attached to the player.");
            Assert.Greater(visual.GetComponentsInChildren<Renderer>().Length,10);
            var follow=player.GetComponentInChildren<ThirdPersonCamera>();Assert.IsNotNull(follow);
            player.Teleport(new Vector3(0,.05f,-60),Quaternion.Euler(0,90,0));yield return null;yield return null;
            Assert.Greater(Vector3.Distance(follow.View.transform.position,player.transform.position),2.4f);
            var local=Quaternion.Inverse(player.transform.rotation)*(follow.View.transform.position-player.transform.position);
            Assert.Less(local.z,-2,"Camera should be behind the survivor.");
            keyboard=InputSystem.AddDevice<Keyboard>();
            var start=player.transform.position;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W));
            yield return new WaitForSeconds(.45f);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;
            Assert.Greater(player.transform.position.x-start.x,.6f,"Forward input must move along the camera heading.");
            Assert.Less(Mathf.Abs(player.transform.position.z-start.z),.3f);
            Assert.Less(Vector3.Distance(follow.transform.position,player.transform.position+Vector3.up*1.5f),.05f);
            Assert.IsNotNull(Camera.main);Assert.AreEqual(60,Application.targetFrameRate);
        }
        [UnityTest] public IEnumerator CameraPullsInForObstacle_AndRecovers()
        {
            var player=session.Player;player.Teleport(new Vector3(0,.05f,-60),Quaternion.identity);
            yield return null;yield return null;
            var follow=player.GetComponentInChildren<ThirdPersonCamera>();float full=follow.Distance;
            var obstacle=GameObject.CreatePrimitive(PrimitiveType.Cube);
            obstacle.transform.position=follow.transform.position+(follow.View.transform.position-follow.transform.position).normalized*2f;
            obstacle.transform.localScale=new Vector3(3,3,.3f);
            Physics.SyncTransforms();yield return null;yield return null;
            Assert.Less(follow.Distance,full-1,"Camera boom must shorten before a wall.");
            Object.Destroy(obstacle);yield return new WaitForSeconds(.5f);
            Assert.Greater(follow.Distance,full-.25f,"Camera should ease back out after the obstacle disappears.");
        }
        [UnityTest] public IEnumerator CameraRayFindsNearbyCrate_ButCannotInteractFromFarAway()
        {
            var player=session.Player;
            var crate=Object.FindObjectsByType<ContainerInteractable>(FindObjectsInactive.Include)[0];
            var collider=crate.GetComponent<Collider>();Assert.IsNotNull(collider);
            player.Teleport(new Vector3(collider.bounds.center.x,.05f,collider.bounds.center.z-2f),Quaternion.identity);
            yield return null;
            // Exercise the actual camera-ray focus code with a deterministic camera pose.
            player.enabled=false;var follow=player.GetComponentInChildren<ThirdPersonCamera>();follow.enabled=false;
            var view=follow.View.transform;view.position=player.transform.position+new Vector3(.4f,1.8f,-3.2f);
            view.LookAt(collider.bounds.center);yield return null;yield return null;
            Assert.AreSame(crate,session.Interactor.Current,"The third-person ray must focus the nearby crate.");
            player.transform.position+=Vector3.back*6;view.position+=Vector3.back*6;view.LookAt(collider.bounds.center);
            yield return null;yield return null;
            Assert.IsNull(session.Interactor.Current,"Camera framing must not bypass the player's reach limit.");
        }
    }
}
