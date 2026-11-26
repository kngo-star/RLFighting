"""DQN mit Action Masking (Deep Q-Learning aus Woche 9, ergänzt um die Maske).

Normales DQN kennt keine Maske: Es probiert unmögliche Techniken aus und schätzt deren Wert falsch,
der Agent lernt dann kaum etwas. Hier stehen die letzten 28 Zahlen jeder Beobachtung für die Maske.
Damit liegt die Maske auch im Replay Buffer, und zwei Stellen können sie benutzen:

  1. Aktion wählen: zufällige Aktion nur unter den erlaubten (epsilon-greedy), sonst die beste erlaubte.
  2. TD-Ziel:       r + gamma * Q_target(s', a*) mit a* = beste in s' erlaubte Aktion laut Online-Netz.

Punkt 2 ist "Double DQN": Das Online-Netz wählt a*, das Target-Netz bewertet es. Ohne diesen Trick
überschätzt DQN hier den Wert von "nichts tun" und lernt fast nur zu warten.
"""
import numpy as np
import torch as th
import torch.nn.functional as F
from stable_baselines3 import DQN

from .env import MASK_SIZE


def _masks(obs):
    return np.asarray(obs)[..., -MASK_SIZE:] > 0.5


class MaskedDQN(DQN):

    def _masked_argmax(self, obs):
        obs = np.asarray(obs, dtype=np.float32).reshape(-1, self.observation_space.shape[0])
        with th.no_grad():
            q = self.q_net(th.as_tensor(obs, device=self.device)).cpu().numpy()
        q[~_masks(obs)] = -np.inf
        return q.argmax(axis=1)

    def predict(self, observation, state=None, episode_start=None, deterministic=False):
        single = np.asarray(observation).ndim == 1
        actions = self._masked_argmax(observation)
        if not deterministic:  # epsilon-greedy, aber nur unter erlaubten Aktionen
            obs = np.asarray(observation).reshape(len(actions), -1)
            for i in range(len(actions)):
                if np.random.rand() < self.exploration_rate:
                    actions[i] = np.random.choice(np.flatnonzero(_masks(obs[i])))
        return (actions[0] if single else actions), state

    def _sample_action(self, learning_starts, action_noise=None, n_envs=1):
        if self.num_timesteps < learning_starts:  # Aufwärmphase: zufällig, aber erlaubt
            obs = np.asarray(self._last_obs).reshape(n_envs, -1)
            action = np.array([np.random.choice(np.flatnonzero(_masks(o))) for o in obs])
        else:
            action, _ = self.predict(self._last_obs, deterministic=False)
        return action, action

    def train(self, gradient_steps, batch_size=100):
        self.policy.set_training_mode(True)
        self._update_learning_rate(self.policy.optimizer)
        losses = []
        for _ in range(gradient_steps):
            data = self.replay_buffer.sample(batch_size, env=self._vec_normalize_env)
            with th.no_grad():
                allowed = data.next_observations[:, -MASK_SIZE:] > 0.5
                best = self.q_net(data.next_observations).masked_fill(~allowed, -1e9).argmax(dim=1, keepdim=True)
                next_q = th.gather(self.q_net_target(data.next_observations), dim=1, index=best)  # Double DQN
                target = data.rewards + (1 - data.dones) * self.gamma * next_q
            current = th.gather(self.q_net(data.observations), dim=1, index=data.actions.long())
            loss = F.smooth_l1_loss(current, target)
            losses.append(loss.item())
            self.policy.optimizer.zero_grad()
            loss.backward()
            th.nn.utils.clip_grad_norm_(self.policy.parameters(), self.max_grad_norm)
            self.policy.optimizer.step()
        self._n_updates += gradient_steps
        self.logger.record("train/n_updates", self._n_updates, exclude="tensorboard")
        self.logger.record("train/loss", np.mean(losses))
