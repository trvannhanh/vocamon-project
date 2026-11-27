'use client';

import React, { useState, useCallback, useEffect } from 'react';
import {
  Table, Button, Input, Space, Typography, Tag, Tooltip, Popconfirm,
  Modal, Form, Drawer, Avatar, App, Divider, Select, Empty,
} from 'antd';
import type { ColumnsType } from 'antd/es/table';
import {
  PlusOutlined, SearchOutlined, EditOutlined, DeleteOutlined,
  TeamOutlined, UserAddOutlined, UserDeleteOutlined, ReloadOutlined,
} from '@ant-design/icons';
import { authApi, endpoints } from '@/services/api';

const { Title, Text } = Typography;

// ─── Types ────────────────────────────────────────────────────────────────────

interface GroupMember {
  userId: number;
  username: string;
  email: string;
  avatarUrl?: string;
  joinedAt: string;
}

interface UserGroup {
  id: number;
  name: string;
  description?: string;
  memberCount: number;
  createdByUserId: number;
  createdByUsername?: string;
  createdAt: string;
}

interface UserGroupDetail extends UserGroup {
  members: GroupMember[];
}

interface PagedResult<T> {
  items: T[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
}

interface UserOption {
  id: number;
  username: string;
  email: string;
}

// ─── Component ────────────────────────────────────────────────────────────────

export default function GroupsPage() {
  const { message } = App.useApp();
  const [groups, setGroups] = useState<UserGroup[]>([]);
  const [total, setTotal] = useState(0);
  const [loading, setLoading] = useState(false);
  const [pageNumber, setPageNumber] = useState(1);
  const [pageSize, setPageSize] = useState(15);
  const [search, setSearch] = useState('');
  const [searchInput, setSearchInput] = useState('');

  // Create / Edit modal
  const [modalOpen, setModalOpen] = useState(false);
  const [editingGroup, setEditingGroup] = useState<UserGroup | null>(null);
  const [formSubmitting, setFormSubmitting] = useState(false);
  const [form] = Form.useForm();

  // Member drawer
  const [drawerOpen, setDrawerOpen] = useState(false);
  const [drawerGroup, setDrawerGroup] = useState<UserGroupDetail | null>(null);
  const [drawerLoading, setDrawerLoading] = useState(false);
  const [addMemberUserIds, setAddMemberUserIds] = useState<number[]>([]);
  const [bulkEmailsText, setBulkEmailsText] = useState('');
  const [addingMembers, setAddingMembers] = useState(false);
  const [userOptions, setUserOptions] = useState<UserOption[]>([]);
  const [userSearchLoading, setUserSearchLoading] = useState(false);

  // ─── Fetch helpers ──────────────────────────────────────────────────────────

  const fetchGroups = useCallback(async () => {
    setLoading(true);
    try {
      const params: Record<string, unknown> = { pageNumber, pageSize };
      if (search) params.search = search;
      const { data } = await authApi.get(endpoints.adminGroups, { params });
      // API returns plain array (not PagedResult)
      const arr: UserGroup[] = Array.isArray(data) ? data : (data.items ?? []);
      setGroups(arr);
      setTotal(data.totalCount ?? arr.length);
    } catch {
      message.error('Failed to load groups');
    } finally {
      setLoading(false);
    }
  }, [pageNumber, pageSize, search]);

  useEffect(() => { fetchGroups(); }, [fetchGroups]);

  const fetchGroupDetail = async (id: number) => {
    setDrawerLoading(true);
    try {
      const { data } = await authApi.get<UserGroupDetail>(endpoints.adminGroupDetail(id));
      setDrawerGroup(data);
    } catch {
      message.error('Failed to load group details');
    } finally {
      setDrawerLoading(false);
    }
  };

  const searchUsers = async (keyword: string) => {
    if (!keyword || keyword.length < 2) { setUserOptions([]); return; }
    setUserSearchLoading(true);
    try {
      const { data } = await authApi.get<UserOption[] | PagedResult<UserOption>>(endpoints.users, {
        params: { pageNumber: 1, pageSize: 20, name: keyword },
      });
      setUserOptions(Array.isArray(data) ? data : (data.items ?? []));
    } catch {
      setUserOptions([]);
    } finally {
      setUserSearchLoading(false);
    }
  };

  // ─── Handlers ───────────────────────────────────────────────────────────────

  const openCreateModal = () => {
    setEditingGroup(null);
    setModalOpen(true);
  };

  const openEditModal = (group: UserGroup) => {
    setEditingGroup(group);
    setModalOpen(true);
  };

  const handleModalSubmit = async () => {
    let values: { name: string; description?: string };
    try { values = await form.validateFields(); } catch { return; }

    setFormSubmitting(true);
    try {
      if (editingGroup) {
        await authApi.put(endpoints.adminGroupDetail(editingGroup.id), values);
        message.success('Group updated');
      } else {
        await authApi.post(endpoints.adminGroups, values);
        message.success('Group created');
      }
      setModalOpen(false);
      fetchGroups();
    } catch {
      message.error(editingGroup ? 'Update failed' : 'Create failed');
    } finally {
      setFormSubmitting(false);
    }
  };

  const handleDelete = async (id: number) => {
    try {
      await authApi.delete(endpoints.adminGroupDetail(id));
      message.success('Group deleted');
      fetchGroups();
    } catch {
      message.error('Delete failed');
    }
  };

  const openDrawer = async (group: UserGroup) => {
    setDrawerOpen(true);
    setDrawerGroup(null);
    setAddMemberUserIds([]);
    setBulkEmailsText('');
    setUserOptions([]);
    await fetchGroupDetail(group.id);
  };

  const handleAddMembersBulk = async () => {
    if (!drawerGroup) return;
    const emails = bulkEmailsText
      .split(/[\s,;]+/)
      .map(e => e.trim())
      .filter(Boolean);
    if (addMemberUserIds.length === 0 && emails.length === 0) return;

    setAddingMembers(true);
    try {
      const { data } = await authApi.post<{
        addedCount?: number;
        alreadyMemberCount?: number;
        notFoundEmails?: string[];
      }>(endpoints.adminGroupMembersBulk(drawerGroup.id), {
        userIds: addMemberUserIds,
        emails,
      });
      const added = data?.addedCount ?? 0;
      const already = data?.alreadyMemberCount ?? 0;
      const missing = data?.notFoundEmails?.length ?? 0;
      message.success(`Added ${added} member(s)${already ? `, ${already} already in group` : ''}${missing ? `, ${missing} email(s) not found` : ''}.`);
      setAddMemberUserIds([]);
      setBulkEmailsText('');
      setUserOptions([]);
      await fetchGroupDetail(drawerGroup.id);
      fetchGroups();
    } catch {
      message.error('Failed to add members');
    } finally {
      setAddingMembers(false);
    }
  };

  const handleRemoveMember = async (userId: number) => {
    if (!drawerGroup) return;
    try {
      await authApi.delete(endpoints.adminGroupMember(drawerGroup.id, userId));
      message.success('Member removed');
      await fetchGroupDetail(drawerGroup.id);
    } catch {
      message.error('Failed to remove member');
    }
  };

  // ─── Table columns ──────────────────────────────────────────────────────────

  const columns: ColumnsType<UserGroup> = [
    {
      title: 'Name',
      dataIndex: 'name',
      key: 'name',
      render: (name: string, record) => (
        <Button type="link" onClick={() => openDrawer(record)} style={{ padding: 0 }}>
          {name}
        </Button>
      ),
    },
    {
      title: 'Description',
      dataIndex: 'description',
      key: 'description',
      ellipsis: true,
      render: (desc?: string) => desc ? <Text type="secondary">{desc}</Text> : <Text type="secondary" italic>—</Text>,
    },
    {
      title: 'Members',
      dataIndex: 'memberCount',
      key: 'memberCount',
      width: 100,
      render: (count: number) => <Tag icon={<TeamOutlined />} color="blue">{count}</Tag>,
    },
    {
      title: 'Created By',
      dataIndex: 'createdByUsername',
      key: 'createdByUsername',
      width: 140,
      render: (name?: string) => <Text>{name ?? '—'}</Text>,
    },
    {
      title: 'Created At',
      dataIndex: 'createdAt',
      key: 'createdAt',
      width: 160,
      render: (date: string) => new Date(date).toLocaleDateString('vi-VN'),
    },
    {
      title: 'Actions',
      key: 'actions',
      width: 110,
      render: (_, record) => (
        <Space size="small">
          <Tooltip title="Edit">
            <Button size="small" icon={<EditOutlined />} onClick={() => openEditModal(record)} />
          </Tooltip>
          <Tooltip title="Delete">
            <Popconfirm
              title={`Delete group "${record.name}"?`}
              description="This will remove the group and all its members."
              okText="Delete"
              okButtonProps={{ danger: true }}
              onConfirm={() => handleDelete(record.id)}
            >
              <Button size="small" danger icon={<DeleteOutlined />} />
            </Popconfirm>
          </Tooltip>
        </Space>
      ),
    },
  ];

  // ─── Render ─────────────────────────────────────────────────────────────────

  return (
    <div>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 16 }}>
        <Space>
          <Input
            placeholder="Search groups..."
            prefix={<SearchOutlined />}
            value={searchInput}
            onChange={e => setSearchInput(e.target.value)}
            onPressEnter={() => { setSearch(searchInput); setPageNumber(1); }}
            allowClear
            onClear={() => { setSearchInput(''); setSearch(''); setPageNumber(1); }}
            style={{ width: 260 }}
          />
          <Button icon={<ReloadOutlined />} onClick={fetchGroups} />
        </Space>
        <Button type="primary" icon={<PlusOutlined />} onClick={openCreateModal}>
          New Group
        </Button>
      </div>

      <Table
        rowKey="id"
        columns={columns}
        dataSource={groups}
        loading={loading}
        pagination={{
          current: pageNumber,
          pageSize,
          total,
          showSizeChanger: true,
          showTotal: (t) => `${t} groups`,
          onChange: (page, size) => { setPageNumber(page); setPageSize(size); },
        }}
      />

      {/* Create / Edit modal */}
      <Modal
        title={editingGroup ? 'Edit Group' : 'Create Group'}
        open={modalOpen}
        onOk={handleModalSubmit}
        onCancel={() => setModalOpen(false)}
        confirmLoading={formSubmitting}
        okText={editingGroup ? 'Save' : 'Create'}
        destroyOnHidden
      >
        <Form
          form={form}
          layout="vertical"
          style={{ marginTop: 16 }}
          initialValues={editingGroup ? { name: editingGroup.name, description: editingGroup.description } : undefined}
        >
          <Form.Item
            name="name"
            label="Group Name"
            rules={[{ required: true, message: 'Please enter a group name' }, { max: 100 }]}
          >
            <Input placeholder="e.g. Beta Testers" />
          </Form.Item>
          <Form.Item name="description" label="Description" rules={[{ max: 500 }]}>
            <Input.TextArea rows={3} placeholder="Optional description..." />
          </Form.Item>
        </Form>
      </Modal>

      {/* Member management drawer */}
      <Drawer
        title={drawerGroup ? `Members: ${drawerGroup.name}` : 'Group Members'}
        open={drawerOpen}
        onClose={() => setDrawerOpen(false)}
        size="large"
        loading={drawerLoading}
      >
        {drawerGroup && (
          <>
            {drawerGroup.description && (
              <Text type="secondary" style={{ display: 'block', marginBottom: 16 }}>
                {drawerGroup.description}
              </Text>
            )}

            <div style={{ display: 'flex', flexDirection: 'column', gap: 8, marginBottom: 16 }}>
              <Select
                mode="multiple"
                showSearch
                style={{ width: '100%' }}
                placeholder="Search and select one or more users..."
                filterOption={false}
                onSearch={searchUsers}
                loading={userSearchLoading}
                value={addMemberUserIds}
                onChange={vals => setAddMemberUserIds(vals)}
                notFoundContent={userSearchLoading ? 'Searching...' : 'Type 2+ chars to search users'}
                options={userOptions.map(u => ({
                  value: u.id,
                  label: `${u.username} (${u.email})`,
                }))}
              />
              <Input.TextArea
                rows={2}
                placeholder="Or paste multiple user emails separated by commas, spaces, or newlines..."
                value={bulkEmailsText}
                onChange={e => setBulkEmailsText(e.target.value)}
              />
              <Button
                type="primary"
                icon={<UserAddOutlined />}
                loading={addingMembers}
                disabled={addMemberUserIds.length === 0 && bulkEmailsText.trim().length === 0}
                onClick={handleAddMembersBulk}
              >
                Add Selected / Emails to Group
              </Button>
            </div>

            <Divider style={{ marginTop: 0 }}>
              <Text type="secondary">{drawerGroup.memberCount} member{drawerGroup.memberCount !== 1 ? 's' : ''}</Text>
            </Divider>

            {drawerGroup.members.length === 0 ? (
              <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description="No members yet" />
            ) : (
              <div style={{ display: 'flex', flexDirection: 'column' }}>
                {drawerGroup.members.map((member, idx) => (
                  <div
                    key={member.userId}
                    style={{
                      display: 'flex',
                      alignItems: 'center',
                      justifyContent: 'space-between',
                      gap: 12,
                      padding: '12px 0',
                      borderBottom: idx < drawerGroup.members.length - 1 ? '1px solid var(--border)' : undefined,
                    }}
                  >
                    <div style={{ display: 'flex', alignItems: 'center', gap: 12, minWidth: 0 }}>
                      <Avatar src={member.avatarUrl} style={{ background: '#1677ff', flexShrink: 0 }}>
                        {!member.avatarUrl && member.username[0]?.toUpperCase()}
                      </Avatar>
                      <div style={{ minWidth: 0 }}>
                        <div style={{ fontWeight: 500 }}>{member.username}</div>
                        <Space orientation="vertical" size={0}>
                          <Text type="secondary" style={{ fontSize: 12 }}>{member.email}</Text>
                          <Text type="secondary" style={{ fontSize: 11 }}>
                            Joined {new Date(member.joinedAt).toLocaleDateString('vi-VN')}
                          </Text>
                        </Space>
                      </div>
                    </div>
                    <Popconfirm
                      title="Remove this member?"
                      okText="Remove"
                      okButtonProps={{ danger: true }}
                      onConfirm={() => handleRemoveMember(member.userId)}
                    >
                      <Button size="small" type="text" danger icon={<UserDeleteOutlined />} />
                    </Popconfirm>
                  </div>
                ))}
              </div>
            )}
          </>
        )}
      </Drawer>
    </div>
  );
}
