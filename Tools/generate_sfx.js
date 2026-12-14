#!/usr/bin/env node
/**
 * Synthesises the game's sound effects into Assets/Sounds as 16-bit mono WAV files.
 *
 * The assignment art pack has no audio, so every sound here is generated from scratch
 * (oscillators, filtered noise and envelopes). That keeps the project free of licensing
 * questions and makes the sounds reproducible: noise uses a seeded PRNG, so running the
 * script again produces byte-identical files.
 *
 * Usage:  node Tools/generate_sfx.js
 */
'use strict';

const fs = require('fs');
const path = require('path');

const SAMPLE_RATE = 22050;
const OUTPUT_DIR = path.join(__dirname, '..', 'Assets', 'Sounds');

// ---------------------------------------------------------------- helpers

/** Mulberry32: tiny deterministic PRNG so the generated noise is reproducible. */
function createRandom(seed) {
  let state = seed >>> 0;
  return function next() {
    state = (state + 0x6d2b79f5) >>> 0;
    let t = state;
    t = Math.imul(t ^ (t >>> 15), t | 1);
    t ^= t + Math.imul(t ^ (t >>> 7), t | 61);
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

const TAU = Math.PI * 2;
const noteFrequency = (semitonesFromA4) => 440 * Math.pow(2, semitonesFromA4 / 12);
const NOTE = {
  C5: noteFrequency(3), E5: noteFrequency(7), F5: noteFrequency(8), G5: noteFrequency(10),
  A5: noteFrequency(12), B5: noteFrequency(14), C6: noteFrequency(15), D6: noteFrequency(17),
  E6: noteFrequency(19), G6: noteFrequency(22), C7: noteFrequency(27), E7: noteFrequency(31),
};

function createBuffer(seconds) {
  return new Float32Array(Math.ceil(seconds * SAMPLE_RATE));
}

/** Adds `source(t)` into the buffer between `start` and `start + duration` seconds. */
function mix(buffer, start, duration, source) {
  const first = Math.max(0, Math.floor(start * SAMPLE_RATE));
  const last = Math.min(buffer.length, Math.floor((start + duration) * SAMPLE_RATE));
  for (let i = first; i < last; i++) {
    buffer[i] += source(i / SAMPLE_RATE - start);
  }
}

/** Attack / exponential decay envelope. */
const envelope = (t, attack, decay) => (t < attack ? t / attack : Math.exp(-(t - attack) / decay));

/** Short percussive noise burst through a one-pole low-pass filter. */
function noiseBurst(buffer, start, duration, amplitude, decay, smoothing, random) {
  let filtered = 0;
  mix(buffer, start, duration, (t) => {
    filtered += smoothing * ((random() * 2 - 1) - filtered);
    return filtered * amplitude * envelope(t, 0.0008, decay);
  });
}

/** Bell-like tone: sine fundamental plus a quieter, faster-decaying inharmonic partial. */
function chime(buffer, start, frequency, amplitude, decay) {
  mix(buffer, start, decay * 6, (t) => {
    const body = Math.sin(TAU * frequency * t) * envelope(t, 0.004, decay);
    const shimmer = 0.35 * Math.sin(TAU * frequency * 2.76 * t) * envelope(t, 0.002, decay * 0.4);
    return amplitude * (body + shimmer);
  });
}

/** Brassy chord stab: a few harmonics per note, slight vibrato. */
function brassChord(buffer, start, duration, frequencies, amplitude) {
  mix(buffer, start, duration + 0.25, (t) => {
    const attack = Math.min(1, t / 0.03);
    const release = t > duration ? Math.exp(-(t - duration) / 0.08) : 1;
    const vibrato = 1 + 0.004 * Math.sin(TAU * 5.5 * t);
    let sample = 0;
    for (const frequency of frequencies) {
      for (let harmonic = 1; harmonic <= 5; harmonic++) {
        sample += Math.sin(TAU * frequency * harmonic * vibrato * t) / (harmonic * 1.6);
      }
    }
    return (amplitude * attack * release * sample) / frequencies.length;
  });
}

function coinPings(buffer, start, end, count, amplitude, random) {
  for (let i = 0; i < count; i++) {
    const at = start + random() * (end - start);
    chime(buffer, at, 2000 + random() * 2200, amplitude * (0.5 + random() * 0.5), 0.035);
  }
}

/** Crossfades the tail into the head so the clip loops without a click. */
function makeSeamlessLoop(buffer, loopSeconds) {
  const loopLength = Math.round(loopSeconds * SAMPLE_RATE);
  const fade = buffer.length - loopLength;
  const looped = buffer.slice(0, loopLength);
  for (let i = 0; i < fade; i++) {
    const w = i / fade;
    looped[i] = buffer[i] * w + buffer[loopLength + i] * (1 - w);
  }
  return looped;
}

function writeWav(fileName, samples, peak = 0.9) {
  // Normalise to a consistent peak, then soft-clip anything that would still overshoot.
  let max = 0;
  for (const s of samples) max = Math.max(max, Math.abs(s));
  const gain = max > 0 ? peak / max : 1;

  const data = Buffer.alloc(samples.length * 2);
  for (let i = 0; i < samples.length; i++) {
    const value = Math.tanh(samples[i] * gain * 1.1) / Math.tanh(1.1);
    data.writeInt16LE(Math.round(Math.max(-1, Math.min(1, value)) * 32767), i * 2);
  }

  const header = Buffer.alloc(44);
  header.write('RIFF', 0);
  header.writeUInt32LE(36 + data.length, 4);
  header.write('WAVE', 8);
  header.write('fmt ', 12);
  header.writeUInt32LE(16, 16); // PCM chunk size
  header.writeUInt16LE(1, 20); // PCM format
  header.writeUInt16LE(1, 22); // mono
  header.writeUInt32LE(SAMPLE_RATE, 24);
  header.writeUInt32LE(SAMPLE_RATE * 2, 28); // byte rate
  header.writeUInt16LE(2, 32); // block align
  header.writeUInt16LE(16, 34); // bits per sample
  header.write('data', 36);
  header.writeUInt32LE(data.length, 40);

  const filePath = path.join(OUTPUT_DIR, fileName);
  fs.writeFileSync(filePath, Buffer.concat([header, data]));
  console.log(`  wrote Assets/Sounds/${fileName}  (${(samples.length / SAMPLE_RATE).toFixed(2)} s)`);
}

// ---------------------------------------------------------------- sounds

function buttonClick() {
  const buffer = createBuffer(0.07);
  mix(buffer, 0, 0.07, (t) => {
    const frequency = 1500 - 7000 * t;
    return Math.sin(TAU * frequency * t) * envelope(t, 0.001, 0.012);
  });
  noiseBurst(buffer, 0, 0.01, 0.3, 0.002, 0.6, createRandom(1));
  return buffer;
}

function leverPull() {
  const random = createRandom(2);
  const buffer = createBuffer(0.55);
  // Ratchet clicks speeding up as the lever goes down.
  [0.0, 0.035, 0.065, 0.09, 0.11, 0.128, 0.144].forEach((at) => {
    noiseBurst(buffer, at, 0.02, 0.45, 0.004, 0.45, random);
  });
  // Clunk at the bottom of the travel.
  mix(buffer, 0.17, 0.3, (t) => {
    const frequency = 110 * Math.exp(-t * 4) + 55;
    return 0.9 * Math.sin(TAU * frequency * t) * envelope(t, 0.002, 0.07);
  });
  noiseBurst(buffer, 0.17, 0.05, 0.5, 0.01, 0.25, random);
  // Spring "boing" as it returns.
  mix(buffer, 0.26, 0.29, (t) => {
    const frequency = 210 + 40 * Math.sin(TAU * 18 * t);
    return 0.18 * Math.sin(TAU * frequency * t) * envelope(t, 0.01, 0.09);
  });
  return buffer;
}

function reelSpinLoop() {
  const random = createRandom(3);
  const loopSeconds = 1.0;
  const buffer = createBuffer(loopSeconds + 0.06);
  // Symbol "ticks" passing the window: 20 per second (an integer, so the loop stays in time).
  for (let i = 0; i < 22; i++) {
    noiseBurst(buffer, i / 20, 0.02, 0.32, 0.003, 0.35, random);
  }
  // Motor hum: whole-number frequencies complete full cycles inside the 1 s loop.
  mix(buffer, 0, loopSeconds + 0.06, (t) => 0.07 * Math.sin(TAU * 60 * t) + 0.04 * Math.sin(TAU * 120 * t));
  return makeSeamlessLoop(buffer, loopSeconds);
}

function reelStop() {
  const buffer = createBuffer(0.3);
  mix(buffer, 0, 0.3, (t) => {
    const frequency = 170 * Math.exp(-t * 18) + 70;
    return Math.sin(TAU * frequency * t) * envelope(t, 0.001, 0.05);
  });
  noiseBurst(buffer, 0, 0.03, 0.55, 0.006, 0.55, createRandom(4));
  chime(buffer, 0.002, 950, 0.08, 0.03);
  return buffer;
}

function anticipationLoop() {
  const loopSeconds = 1.0;
  const buffer = createBuffer(loopSeconds);
  // Pitch wobbles 4x and volume pulses 8x per second; both are whole numbers, and the
  // average pitch (520 Hz) completes whole cycles, so the loop point is seamless.
  let phase = 0;
  for (let i = 0; i < buffer.length; i++) {
    const t = i / SAMPLE_RATE;
    const frequency = 520 + 60 * Math.sin(TAU * 4 * t);
    phase += (TAU * frequency) / SAMPLE_RATE;
    const tremolo = 0.6 + 0.4 * Math.sin(TAU * 8 * t);
    buffer[i] = 0.5 * Math.tanh(2.5 * Math.sin(phase)) * tremolo;
  }
  return buffer;
}

function winSmall() {
  const buffer = createBuffer(0.9);
  [NOTE.C5, NOTE.E5, NOTE.G5, NOTE.C6].forEach((frequency, i) => chime(buffer, i * 0.09, frequency, 0.5, 0.16));
  return buffer;
}

function winBig() {
  const random = createRandom(5);
  const buffer = createBuffer(2.0);
  [NOTE.C5, NOTE.E5, NOTE.G5, NOTE.C6, NOTE.E6, NOTE.G6, NOTE.C7].forEach((frequency, i) => {
    chime(buffer, i * 0.065, frequency, 0.45, 0.14);
  });
  brassChord(buffer, 0.5, 1.0, [NOTE.C5, NOTE.E5, NOTE.G5, NOTE.C6], 0.55);
  coinPings(buffer, 0.5, 1.8, 26, 0.22, random);
  return buffer;
}

function jackpot() {
  const random = createRandom(6);
  const buffer = createBuffer(3.4);
  const chords = [
    [0.0, 0.22, [NOTE.C5, NOTE.E5, NOTE.G5]],
    [0.27, 0.22, [NOTE.C5, NOTE.E5, NOTE.G5]],
    [0.54, 0.3, [NOTE.F5, NOTE.A5, NOTE.C6]],
    [0.9, 0.3, [NOTE.G5, NOTE.B5, NOTE.D6]],
    [1.26, 1.6, [NOTE.C6, NOTE.E6, NOTE.G6]],
  ];
  chords.forEach(([start, duration, frequencies]) => brassChord(buffer, start, duration, frequencies, 0.7));
  coinPings(buffer, 0.2, 3.1, 70, 0.2, random);
  [NOTE.C6, NOTE.E6, NOTE.G6, NOTE.C7].forEach((frequency, i) => chime(buffer, 1.26 + i * 0.08, frequency, 0.3, 0.3));
  return buffer;
}

function freeSpins() {
  const random = createRandom(7);
  const buffer = createBuffer(1.5);
  // Rising sweep.
  let phase = 0;
  const sweepLength = Math.round(0.6 * SAMPLE_RATE);
  for (let i = 0; i < sweepLength; i++) {
    const t = i / SAMPLE_RATE;
    const frequency = 300 * Math.pow(5, t / 0.6);
    phase += (TAU * frequency) / SAMPLE_RATE;
    buffer[i] += 0.35 * Math.sin(phase) * Math.min(1, t / 0.05) * (1 - 0.3 * (t / 0.6));
  }
  coinPings(buffer, 0.45, 1.2, 18, 0.25, random);
  chime(buffer, 0.6, NOTE.E6, 0.45, 0.25);
  chime(buffer, 0.68, NOTE.G6, 0.4, 0.25);
  chime(buffer, 0.76, NOTE.C7, 0.4, 0.3);
  return buffer;
}

function coinTick() {
  const buffer = createBuffer(0.12);
  chime(buffer, 0, NOTE.E7, 0.6, 0.02);
  chime(buffer, 0.004, NOTE.E7 * 1.5, 0.3, 0.015);
  return buffer;
}

// ---------------------------------------------------------------- main

fs.mkdirSync(OUTPUT_DIR, { recursive: true });
console.log('Generating sound effects');
writeWav('ui_click.wav', buttonClick(), 0.6);
writeWav('lever_pull.wav', leverPull(), 0.8);
writeWav('reel_spin_loop.wav', reelSpinLoop(), 0.45);
writeWav('reel_stop.wav', reelStop(), 0.85);
writeWav('anticipation_loop.wav', anticipationLoop(), 0.35);
writeWav('win_small.wav', winSmall(), 0.75);
writeWav('win_big.wav', winBig(), 0.85);
writeWav('jackpot.wav', jackpot(), 0.9);
writeWav('free_spins.wav', freeSpins(), 0.8);
writeWav('coin_tick.wav', coinTick(), 0.45);
console.log('Done.');
