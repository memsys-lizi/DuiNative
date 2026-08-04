import { TextDecoder, TextEncoder } from "node:util";
import { crc32 } from "./crc32.js";
import type { DuiDocument } from "./schema.js";
import {
  DUI_COMPONENT_API_VERSION,
  DUIB_FORMAT_VERSION,
  DUI_RUNTIME_API_VERSION,
} from "./schema.js";

const MAGIC = new Uint8Array([0x44, 0x55, 0x49, 0x42]);
const HEADER_SIZE = 16;
const CHUNK_HEADER_SIZE = 12;
const encoder = new TextEncoder();
const decoder = new TextDecoder("utf-8", { fatal: true });

interface Chunk {
  readonly id: string;
  readonly payload: Uint8Array;
}

export function writeDuib(document: DuiDocument): Uint8Array {
  const chunks: readonly Chunk[] = [
    { id: "META", payload: encoder.encode(JSON.stringify({
      sourceFile: document.sourceFile,
      viewName: document.viewName,
      sourceHash: document.sourceHash,
      roots: document.roots,
      localStates: document.localStates,
    })) },
    { id: "NODE", payload: encoder.encode(JSON.stringify(document.nodes)) },
    { id: "STYL", payload: encoder.encode(JSON.stringify(document.styles)) },
  ];
  const size = HEADER_SIZE + chunks.reduce(
    (total, chunk) => total + CHUNK_HEADER_SIZE + chunk.payload.byteLength,
    0,
  );
  const output = new Uint8Array(size);
  output.set(MAGIC, 0);
  const view = new DataView(output.buffer);
  view.setUint16(4, document.formatVersion, true);
  view.setUint16(6, document.runtimeApiVersion, true);
  view.setUint16(8, document.componentApiVersion, true);
  view.setUint16(10, 0, true);
  view.setUint32(12, chunks.length, true);

  let offset = HEADER_SIZE;
  for (const chunk of chunks) {
    if (chunk.id.length !== 4) {
      throw new Error(`Chunk id must have four characters: ${chunk.id}`);
    }
    output.set(encoder.encode(chunk.id), offset);
    view.setUint32(offset + 4, chunk.payload.byteLength, true);
    view.setUint32(offset + 8, crc32(chunk.payload), true);
    output.set(chunk.payload, offset + CHUNK_HEADER_SIZE);
    offset += CHUNK_HEADER_SIZE + chunk.payload.byteLength;
  }
  return output;
}

export function readDuib(bytes: Uint8Array): DuiDocument {
  if (bytes.byteLength < HEADER_SIZE || !MAGIC.every((byte, index) => bytes[index] === byte)) {
    throw new Error("DUIB0001: invalid DUIB header");
  }
  const view = new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength);
  const formatVersion = view.getUint16(4, true);
  const runtimeApiVersion = view.getUint16(6, true);
  const componentApiVersion = view.getUint16(8, true);
  const chunkCount = view.getUint32(12, true);
  if (formatVersion !== DUIB_FORMAT_VERSION) {
    throw new Error(`DUIB0002: unsupported format version ${formatVersion}`);
  }
  if (runtimeApiVersion !== DUI_RUNTIME_API_VERSION) {
    throw new Error(
      `DUIB0018: view requires runtime API ${runtimeApiVersion}, ` +
      `but this tool supports ${DUI_RUNTIME_API_VERSION}`,
    );
  }
  if (componentApiVersion !== DUI_COMPONENT_API_VERSION) {
    throw new Error(
      `DUIB0019: view requires component API ${componentApiVersion}, ` +
      `but this tool supports ${DUI_COMPONENT_API_VERSION}`,
    );
  }
  if (chunkCount > 64) {
    throw new Error("DUIB0003: unreasonable chunk count");
  }
  const chunks = new Map<string, unknown>();
  let offset = HEADER_SIZE;
  for (let index = 0; index < chunkCount; index += 1) {
    if (offset + CHUNK_HEADER_SIZE > bytes.byteLength) {
      throw new Error("DUIB0004: truncated chunk header");
    }
    const id = decoder.decode(bytes.subarray(offset, offset + 4));
    const length = view.getUint32(offset + 4, true);
    const expectedCrc = view.getUint32(offset + 8, true);
    offset += CHUNK_HEADER_SIZE;
    if (length > 64 * 1024 * 1024 || offset + length > bytes.byteLength) {
      throw new Error(`DUIB0005: invalid chunk length for ${id}`);
    }
    const payload = bytes.subarray(offset, offset + length);
    if (crc32(payload) !== expectedCrc) {
      throw new Error(`DUIB0006: checksum mismatch for ${id}`);
    }
    chunks.set(id, JSON.parse(decoder.decode(payload)) as unknown);
    offset += length;
  }
  if (offset !== bytes.byteLength) {
    throw new Error("DUIB0007: trailing data");
  }
  const meta = requiredObject(chunks, "META");
  const nodes = requiredArray(chunks, "NODE");
  const styles = requiredArray(chunks, "STYL");
  return {
    formatVersion,
    runtimeApiVersion,
    componentApiVersion,
    sourceFile: requiredString(meta, "sourceFile"),
    viewName: requiredString(meta, "viewName"),
    sourceHash: requiredString(meta, "sourceHash"),
    roots: requiredNumberArray(meta, "roots"),
    localStates: requiredArrayFromObject(meta, "localStates") as DuiDocument["localStates"],
    nodes: nodes as unknown as DuiDocument["nodes"],
    styles: styles as unknown as DuiDocument["styles"],
  };
}

function requiredObject(chunks: ReadonlyMap<string, unknown>, id: string): Record<string, unknown> {
  const value = chunks.get(id);
  if (!value || typeof value !== "object" || Array.isArray(value)) {
    throw new Error(`DUIB0008: missing or invalid ${id} chunk`);
  }
  return value as Record<string, unknown>;
}

function requiredArray(chunks: ReadonlyMap<string, unknown>, id: string): readonly unknown[] {
  const value = chunks.get(id);
  if (!Array.isArray(value)) {
    throw new Error(`DUIB0008: missing or invalid ${id} chunk`);
  }
  return value;
}

function requiredString(value: Record<string, unknown>, key: string): string {
  if (typeof value[key] !== "string") throw new Error(`DUIB0009: invalid ${key}`);
  return value[key];
}

function requiredNumberArray(value: Record<string, unknown>, key: string): readonly number[] {
  const item = value[key];
  if (!Array.isArray(item) || item.some((entry) => typeof entry !== "number")) {
    throw new Error(`DUIB0009: invalid ${key}`);
  }
  return item;
}

function requiredArrayFromObject(value: Record<string, unknown>, key: string): readonly unknown[] {
  const item = value[key];
  if (!Array.isArray(item)) throw new Error(`DUIB0009: invalid ${key}`);
  return item;
}
