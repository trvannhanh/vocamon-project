'use client';

import React, { useMemo, useState } from 'react';
import {
  Alert,
  App,
  Button,
  Input,
  Modal,
  Space,
  Table,
  Tag,
  Typography,
} from 'antd';
import type { ColumnsType } from 'antd/es/table';
import {
  CheckCircleOutlined,
  DownloadOutlined,
  ExperimentOutlined,
  FileTextOutlined,
  UploadOutlined,
} from '@ant-design/icons';

export interface BulkOperationRowError {
  rowIndex: number;
  key?: string | null;
  errorCode: string;
  message: string;
}

export interface BulkOperationResult<TItem = unknown> {
  dryRun: boolean;
  totalSubmitted: number;
  succeededCount: number;
  skippedCount: number;
  failedCount: number;
  createdItems?: TItem[];
  errors: BulkOperationRowError[];
}

export interface CsvCoercionSchema {
  numericFields?: string[];
  booleanFields?: string[];
  /** Optional fallback row transform after CSV/JSON parsing */
  transformRow?: (row: Record<string, unknown>) => Record<string, unknown>;
}

interface BulkImportModalProps<TItem = unknown> {
  open: boolean;
  onClose: () => void;
  title: string;
  subtitle?: string;
  sampleRows: Record<string, unknown>[];
  sampleCsv?: string;
  templateFilePrefix: string;
  csvSchema?: CsvCoercionSchema;
  previewColumns?: ColumnsType<Record<string, unknown>>;
  extraControls?: React.ReactNode;
  validateRows?: (rows: Record<string, unknown>[]) => BulkOperationRowError[];
  onSubmitBulk: (
    rows: Record<string, unknown>[],
    dryRun: boolean
  ) => Promise<BulkOperationResult<TItem>>;
  onSuccess?: (result: BulkOperationResult<TItem>) => void;
  width?: number;
}

function splitDelimitedLine(line: string, delimiter: string): string[] {
  const cells: string[] = [];
  let current = '';
  let inQuotes = false;

  for (let i = 0; i < line.length; i++) {
    const ch = line[i];
    if (ch === '"') {
      if (inQuotes && line[i + 1] === '"') {
        current += '"';
        i++;
      } else {
        inQuotes = !inQuotes;
      }
    } else if (ch === delimiter && !inQuotes) {
      cells.push(current.trim());
      current = '';
    } else {
      current += ch;
    }
  }
  cells.push(current.trim());
  return cells;
}

function parseDelimitedText(
  rawText: string,
  schema?: CsvCoercionSchema
): Record<string, unknown>[] {
  const lines = rawText
    .replace(/\r\n/g, '\n')
    .replace(/\r/g, '\n')
    .split('\n')
    .map(l => l.trim())
    .filter(l => l.length > 0);

  if (lines.length < 2) {
    throw new Error('CSV/TSV input must include a header row and at least one data row.');
  }

  const headerLine = lines[0];
  const delimiter = headerLine.includes('\t') ? '\t' : ',';
  const headers = splitDelimitedLine(headerLine, delimiter).map(h => h.trim());
  const numSet = new Set((schema?.numericFields ?? []).map(f => f.toLowerCase()));
  const boolSet = new Set((schema?.booleanFields ?? []).map(f => f.toLowerCase()));

  return lines.slice(1).map(line => {
    const values = splitDelimitedLine(line, delimiter);
    const obj: Record<string, unknown> = {};

    headers.forEach((header, idx) => {
      if (!header) return;
      const rawVal = values[idx] ?? '';
      if (rawVal === '') return;

      const lowerHeader = header.toLowerCase();
      if (boolSet.has(lowerHeader)) {
        obj[header] = rawVal.toLowerCase() === 'true' || rawVal === '1';
      } else if (numSet.has(lowerHeader)) {
        const n = Number(rawVal);
        if (!Number.isNaN(n)) obj[header] = n;
      } else {
        obj[header] = rawVal;
      }
    });

    return schema?.transformRow ? schema.transformRow(obj) : obj;
  });
}

function parseBulkInput(
  rawInput: string,
  schema?: CsvCoercionSchema
): Record<string, unknown>[] {
  const trimmed = rawInput.trim();
  if (!trimmed) return [];

  if (trimmed.startsWith('[') || trimmed.startsWith('{')) {
    const parsed: unknown = JSON.parse(trimmed);
    let rows: unknown[];
    if (Array.isArray(parsed)) {
      rows = parsed;
    } else if (parsed && typeof parsed === 'object') {
      const record = parsed as Record<string, unknown>;
      const arrayProp = Object.values(record).find(v => Array.isArray(v));
      if (!arrayProp) {
        throw new Error('JSON object must contain an array property (or paste a JSON array `[...]`).');
      }
      rows = arrayProp as unknown[];
    } else {
      throw new Error('JSON payload must be an array of items.');
    }

    return rows.map(row => {
      if (!row || typeof row !== 'object' || Array.isArray(row)) {
        throw new Error('Each item in JSON array must be an object.');
      }
      const typed = row as Record<string, unknown>;
      return schema?.transformRow ? schema.transformRow(typed) : typed;
    });
  }

  return parseDelimitedText(trimmed, schema);
}

function generateCsvFromSamples(rows: Record<string, unknown>[]): string {
  if (rows.length === 0) return '';
  const headers = Array.from(
    new Set(rows.flatMap(r => Object.keys(r)))
  ).filter(k => !Array.isArray(rows[0]?.[k]) && typeof rows[0]?.[k] !== 'object');

  const escapeCell = (v: unknown) => {
    if (v === null || v === undefined) return '';
    const s = String(v);
    return s.includes(',') || s.includes('"') || s.includes('\n')
      ? `"${s.replace(/"/g, '""')}"`
      : s;
  };

  return [
    headers.join(','),
    ...rows.map(r => headers.map(h => escapeCell(r[h])).join(',')),
  ].join('\n');
}

function normalizeResult<TItem>(raw: Record<string, unknown>): BulkOperationResult<TItem> {
  const errorsRaw = (raw.errors ?? raw.Errors ?? []) as Record<string, unknown>[];
  return {
    dryRun: Boolean(raw.dryRun ?? raw.DryRun),
    totalSubmitted: Number(raw.totalSubmitted ?? raw.TotalSubmitted ?? 0),
    succeededCount: Number(raw.succeededCount ?? raw.SucceededCount ?? 0),
    skippedCount: Number(raw.skippedCount ?? raw.SkippedCount ?? 0),
    failedCount: Number(raw.failedCount ?? raw.FailedCount ?? 0),
    createdItems: (raw.createdItems ?? raw.CreatedItems ?? []) as TItem[],
    errors: errorsRaw.map(e => ({
      rowIndex: Number(e.rowIndex ?? e.RowIndex ?? -1),
      key: (e.key ?? e.Key ?? null) as string | null,
      errorCode: String(e.errorCode ?? e.ErrorCode ?? 'ERROR'),
      message: String(e.message ?? e.Message ?? 'Validation failed'),
    })),
  };
}

export default function BulkImportModal<TItem = unknown>({
  open,
  onClose,
  title,
  subtitle,
  sampleRows,
  sampleCsv,
  templateFilePrefix,
  csvSchema,
  previewColumns,
  extraControls,
  validateRows,
  onSubmitBulk,
  onSuccess,
  width = 860,
}: BulkImportModalProps<TItem>) {
  const { message } = App.useApp();
  const [rawText, setRawText] = useState('');
  const [submitting, setSubmitting] = useState(false);
  const [result, setResult] = useState<BulkOperationResult<TItem> | null>(null);
  const [submitError, setSubmitError] = useState<string | null>(null);

  const { rows: parsedRows, parseError } = useMemo(() => {
    if (!rawText.trim()) {
      return { rows: [] as Record<string, unknown>[], parseError: null as string | null };
    }
    try {
      return { rows: parseBulkInput(rawText, csvSchema), parseError: null };
    } catch (err) {
      return {
        rows: [] as Record<string, unknown>[],
        parseError: err instanceof Error ? err.message : 'Unable to parse input.',
      };
    }
  }, [rawText, csvSchema]);

  const clientErrors = useMemo(
    () => (validateRows && parsedRows.length > 0 ? validateRows(parsedRows) : []),
    [parsedRows, validateRows]
  );

  const errorMap = useMemo(() => {
    const map = new Map<number, BulkOperationRowError[]>();
    for (const err of clientErrors) {
      const list = map.get(err.rowIndex) ?? [];
      list.push(err);
      map.set(err.rowIndex, list);
    }
    if (!result?.errors) return map;
    for (const err of result.errors) {
      const list = map.get(err.rowIndex) ?? [];
      list.push(eWithFallback(err));
      map.set(err.rowIndex, list);
    }
    return map;
  }, [clientErrors, result]);

  function eWithFallback(err: BulkOperationRowError): BulkOperationRowError {
    return err;
  }

  const effectiveCsvSample = useMemo(
    () => sampleCsv ?? generateCsvFromSamples(sampleRows),
    [sampleCsv, sampleRows]
  );

  const downloadTemplate = (format: 'json' | 'csv') => {
    const content = format === 'json'
      ? JSON.stringify(sampleRows, null, 2)
      : effectiveCsvSample;
    const blob = new Blob([content], {
      type: format === 'json' ? 'application/json;charset=utf-8' : 'text/csv;charset=utf-8',
    });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = `${templateFilePrefix}-template.${format}`;
    a.click();
    URL.revokeObjectURL(url);
  };

  const handleFileUpload = (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    if (!file) return;
    const reader = new FileReader();
    reader.onload = () => {
      setRawText(typeof reader.result === 'string' ? reader.result : '');
      setResult(null);
      setSubmitError(null);
    };
    reader.readAsText(file);
    e.target.value = '';
  };

  const handleRun = async (dryRun: boolean) => {
    if (parseError || parsedRows.length === 0) {
      message.warning('Provide valid JSON or CSV rows first.');
      return;
    }

    if (clientErrors.length > 0) {
      message.error(`Có ${clientErrors.length} lỗi giới hạn dữ liệu cần chỉnh sửa trước khi gửi.`);
      return;
    }

    setSubmitting(true);
    setSubmitError(null);
    try {
      const rawRes = await onSubmitBulk(parsedRows, dryRun);
      const res = normalizeResult<TItem>(rawRes as unknown as Record<string, unknown>);
      setResult(res);

      if (dryRun) {
        if (res.failedCount === 0) {
          message.success(`Dry-run passed (${res.totalSubmitted} row(s) validated).`);
        } else {
          message.warning(`Dry-run found ${res.failedCount} row issue(s).`);
        }
      } else {
        message.success(
          `Imported ${res.succeededCount} row(s)${res.skippedCount > 0 ? `, ${res.skippedCount} skipped` : ''}.`
        );
        onSuccess?.(res);
        if (res.failedCount === 0) {
          onClose();
        }
      }
    } catch (err: unknown) {
      const axiosErr = err as { response?: { data?: Record<string, unknown> }; message?: string };
      const data = axiosErr.response?.data;
      if (data && ('errors' in data || 'Errors' in data)) {
        const res = normalizeResult<TItem>(data);
        setResult(res);
        message.error(`Import rejected: ${res.failedCount} row(s) failed validation.`);
      } else {
        const msg =
          (data?.message as string | undefined) ||
          (data?.Message as string | undefined) ||
          axiosErr.message ||
          'Bulk request failed';
        setSubmitError(msg);
        message.error(msg);
      }
    } finally {
      setSubmitting(false);
    }
  };

  const tableRows = useMemo(
    () => parsedRows.slice(0, 100).map((row, idx) => ({ ...row, __rowIndex: idx })),
    [parsedRows]
  );

  const inferredColumns: ColumnsType<Record<string, unknown>> = useMemo(() => {
    const statusCol: ColumnsType<Record<string, unknown>>[number] = {
      title: '#',
      key: '__idx',
      width: 56,
      render: (_: unknown, record: Record<string, unknown>) => Number(record.__rowIndex ?? 0),
    };

    const resultCol: ColumnsType<Record<string, unknown>>[number] = {
      title: 'Validation',
      key: '__validation',
      width: 220,
      render: (_: unknown, record: Record<string, unknown>) => {
        const idx = Number(record.__rowIndex ?? -1);
        const rowErrs = errorMap.get(idx);
        if (rowErrs && rowErrs.length > 0) {
          return (
            <div>
              {rowErrs.map((e, i) => (
                <div key={i} style={{ color: '#DC2626', fontSize: 11 }}>
                  <Tag color="red" style={{ fontSize: 10 }}>{e.errorCode}</Tag>
                  {e.message}
                </div>
              ))}
            </div>
          );
        }
        return result ? <Tag color="green">OK</Tag> : <Tag>Pending</Tag>;
      },
    };

    if (previewColumns && previewColumns.length > 0) {
      return [statusCol, ...previewColumns, resultCol];
    }

    const keys = parsedRows.length > 0
      ? Array.from(new Set(parsedRows.flatMap(r => Object.keys(r)))).slice(0, 6)
      : [];

    const dynamicCols: ColumnsType<Record<string, unknown>> = keys.map(k => ({
      title: k,
      dataIndex: k,
      key: k,
      ellipsis: true,
      render: (val: unknown) => {
        if (val === null || val === undefined) return '—';
        if (typeof val === 'object') return JSON.stringify(val);
        return String(val);
      },
    }));

    return [statusCol, ...dynamicCols, resultCol];
  }, [previewColumns, parsedRows, errorMap, result]);

  const handleClose = () => {
    setResult(null);
    setSubmitError(null);
    onClose();
  };

  return (
    <Modal
      open={open}
      onCancel={handleClose}
      width={width}
      title={
        <div>
          <div style={{ fontSize: 15, fontWeight: 600 }}>{title}</div>
          {subtitle && (
            <div style={{ fontSize: 12, fontWeight: 400, color: 'var(--text-muted)' }}>
              {subtitle}
            </div>
          )}
        </div>
      }
      footer={
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
          <Typography.Text type="secondary" style={{ fontSize: 12 }}>
            {parsedRows.length > 0 ? `${parsedRows.length} row(s) ready` : 'Paste JSON or CSV/TSV to preview'}
          </Typography.Text>
          <Space>
            <Button onClick={handleClose}>Cancel</Button>
            <Button
              icon={<ExperimentOutlined />}
              loading={submitting}
              disabled={!!parseError || parsedRows.length === 0 || clientErrors.length > 0}
              onClick={() => handleRun(true)}
            >
              Dry-Run Validate
            </Button>
            <Button
              type="primary"
              icon={<CheckCircleOutlined />}
              loading={submitting}
              disabled={!!parseError || parsedRows.length === 0 || clientErrors.length > 0}
              onClick={() => handleRun(false)}
            >
              Import Commit
            </Button>
          </Space>
        </div>
      }
    >
      <div style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
        {extraControls}

        <div style={{ display: 'flex', flexWrap: 'wrap', gap: 8, alignItems: 'center', justifyContent: 'space-between' }}>
          <Space wrap>
            <Button
              size="small"
              icon={<FileTextOutlined />}
              onClick={() => {
                setRawText(JSON.stringify(sampleRows, null, 2));
                setResult(null);
                setSubmitError(null);
              }}
            >
              Load Sample JSON
            </Button>
            {effectiveCsvSample && (
              <Button
                size="small"
                icon={<FileTextOutlined />}
                onClick={() => {
                  setRawText(effectiveCsvSample);
                  setResult(null);
                  setSubmitError(null);
                }}
              >
                Load Sample CSV
              </Button>
            )}
            <label
              style={{
                display: 'inline-flex',
                alignItems: 'center',
                gap: 6,
                padding: '2px 10px',
                fontSize: 12,
                border: '1px solid var(--border)',
                borderRadius: 6,
                cursor: 'pointer',
                background: 'var(--bg-surface)',
              }}
            >
              <UploadOutlined /> Upload .json / .csv
              <input
                type="file"
                accept=".json,.csv,.tsv,application/json,text/csv"
                onChange={handleFileUpload}
                style={{ display: 'none' }}
              />
            </label>
          </Space>

          <Space>
            <Button size="small" icon={<DownloadOutlined />} onClick={() => downloadTemplate('json')}>
              JSON Template
            </Button>
            {effectiveCsvSample && (
              <Button size="small" icon={<DownloadOutlined />} onClick={() => downloadTemplate('csv')}>
                CSV Template
              </Button>
            )}
          </Space>
        </div>

        <Input.TextArea
          rows={7}
          value={rawText}
          onChange={e => {
            setRawText(e.target.value);
            setResult(null);
            setSubmitError(null);
          }}
          placeholder="Paste a JSON array `[ { ... } ]` or CSV/TSV with headers..."
          style={{ fontFamily: 'var(--font-mono, monospace)', fontSize: 12 }}
        />

        {parseError && (
          <Alert type="error" showIcon title="Parse Error" description={parseError} />
        )}

        {clientErrors.length > 0 && (
          <Alert
            type="warning"
            showIcon
            title={`Phát hiện ${clientErrors.length} lỗi vượt giới hạn ký tự — vui lòng rút ngắn trước khi import`}
            description={
              <div style={{ maxHeight: 110, overflowY: 'auto', fontSize: 12 }}>
                {clientErrors.slice(0, 10).map((err, i) => (
                  <div key={i}>
                    <strong>Row #{err.rowIndex}{err.key ? ` (${err.key})` : ''}:</strong> {err.message}
                  </div>
                ))}
                {clientErrors.length > 10 && (
                  <div>…và {clientErrors.length - 10} lỗi khác (xem cột Validation trong bảng bên dưới).</div>
                )}
              </div>
            }
          />
        )}

        {submitError && (
          <Alert type="error" showIcon title="Request Error" description={submitError} />
        )}

        {result && (
          <Alert
            type={result.failedCount > 0 ? 'warning' : 'success'}
            showIcon
            title={`${result.dryRun ? 'Dry-Run Summary' : 'Import Summary'}: ${result.succeededCount} succeeded, ${result.skippedCount} skipped, ${result.failedCount} failed (out of ${result.totalSubmitted})`}
            description={
              result.errors.filter(e => e.rowIndex < 0).length > 0 ? (
                <div>
                  {result.errors
                    .filter(e => e.rowIndex < 0)
                    .map((e, i) => (
                      <div key={i}>
                        <strong>{e.errorCode}{e.key ? ` (${e.key})` : ''}:</strong> {e.message}
                      </div>
                    ))}
                </div>
              ) : undefined
            }
          />
        )}

        {parsedRows.length > 0 && (
          <Table
            columns={inferredColumns}
            dataSource={tableRows}
            rowKey="__rowIndex"
            size="small"
            pagination={{ pageSize: 8, hideOnSinglePage: true }}
            scroll={{ x: 'max-content' }}
          />
        )}
      </div>
    </Modal>
  );
}
