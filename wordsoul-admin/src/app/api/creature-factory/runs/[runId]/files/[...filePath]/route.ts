import { existsSync, readFileSync } from 'node:fs';
import path from 'node:path';
import { NextResponse } from 'next/server';
import { resolveSafeRunFile } from '@/lib/creatureFactoryRunner';

export const runtime = 'nodejs';
export const dynamic = 'force-dynamic';

const MIME_MAP: Record<string, string> = {
  '.png': 'image/png',
  '.jpg': 'image/jpeg',
  '.jpeg': 'image/jpeg',
  '.webp': 'image/webp',
  '.gif': 'image/gif',
  '.json': 'application/json; charset=utf-8',
};

export async function GET(
  _req: Request,
  context: { params: Promise<{ runId: string; filePath: string[] }> }
) {
  try {
    const { runId, filePath } = await context.params;
    if (!Array.isArray(filePath) || filePath.length === 0) {
      return NextResponse.json({ error: 'File path required.' }, { status: 400 });
    }
    const resolved = resolveSafeRunFile(runId, filePath);
    if (!existsSync(resolved)) {
      return NextResponse.json({ error: 'File not found.' }, { status: 404 });
    }

    const ext = path.extname(resolved).toLowerCase();
    const contentType = MIME_MAP[ext] ?? 'application/octet-stream';
    const data = readFileSync(resolved);

    return new NextResponse(data, {
      status: 200,
      headers: {
        'Content-Type': contentType,
        'Cache-Control': 'no-store',
      },
    });
  } catch (err) {
    const msg = err instanceof Error ? err.message : 'Invalid file request';
    return NextResponse.json({ error: msg }, { status: 400 });
  }
}
