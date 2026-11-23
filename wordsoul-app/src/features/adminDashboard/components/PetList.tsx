import { useState, useEffect } from 'react';
import { useTranslation } from 'react-i18next';

import { assignPetToUser, createPet, createPetsBulk, deletePet, getAllPets, updatePet } from '../../../services/pet';
import { getAllUsers } from '../../../services/user';
import type { PetDto } from '../../../types/PetDto';
import type { UserDto } from '../../../types/UserDto';
import { extractApiError } from '../../../shared/errors';
import { toast } from '../../../shared/toast';


const PetList = () => {
  const { t } = useTranslation(['common', 'pets']);
  const [pets, setPets] = useState<PetDto[]>([]);
  const [selectedPet, setSelectedPet] = useState<PetDto | null>(null);
  const [formData, setFormData] = useState({ name: '', description: '', imageFile: null as File | null, rarity: '', type: '', baseFormId: null, nextEvolutionId: null, requiredLevel: null });
  const [bulkPets, setBulkPets] = useState<File[]>([]); // For bulk create (list files or DTOs, adjust if needed)
  const [users, setUsers] = useState<UserDto[]>([]); // List users for assign
  const [assignForm, setAssignForm] = useState({ userId: 0, initialLevel: 1, initialExperience: 0 });
  const [evolveForm, setEvolveForm] = useState({ userId: 0, experienceToAdd: 0 });
  const [loading, setLoading] = useState(true);
  const [isModalOpen, setIsModalOpen] = useState(false);
  const [petToDelete, setPetToDelete] = useState<number | null>(null);

  useEffect(() => {
    const fetchPets = async () => {
      try {
        const data = await getAllPets();
        setPets(data);
      } catch (error) {
        toast.error(extractApiError(error).message);
      } finally {
        setLoading(false);
      }
    };
    fetchPets();

    const fetchUsers = async () => {
      try {
        const data = await getAllUsers();
        setUsers(data);
      } catch (error) {
        toast.error(extractApiError(error).message);
      }
    };
    fetchUsers();
  }, []);

  const handleCreatePet = async () => {
    const fd = new FormData();
    fd.append('name', formData.name);
    fd.append('description', formData.description);
    if (formData.imageFile) fd.append('imageFile', formData.imageFile);
    fd.append('rarity', formData.rarity);
    fd.append('type', formData.type);
    if (formData.baseFormId) fd.append('baseFormId', formData.baseFormId);
    if (formData.nextEvolutionId) fd.append('nextEvolutionId', formData.nextEvolutionId);
    if (formData.requiredLevel) fd.append('requiredLevel', formData.requiredLevel);

    try {
      const newPet = await createPet(fd);
      setPets([...pets, newPet]);
      setFormData({ name: '', description: '', imageFile: null, rarity: '', type: '', baseFormId: null, nextEvolutionId: null, requiredLevel: null }); // Reset form
      toast.success(t('pets:admin.create_success'));
    } catch (error) {
      toast.error(extractApiError(error).message);
    }
  };

  const handleCreateBulkPets = async () => {
    const data = { pets: bulkPets.map((file) => {
      const fd = new FormData();
      fd.append('imageFile', file);
      return fd;  // Adjust based on bulk DTO if needed
    }) };
    try {
      const newPets = await createPetsBulk(data);
      setPets([...pets, ...newPets]);
      setBulkPets([]); // Reset
      toast.success(t('pets:admin.bulk_create_success'));
    } catch (error) {
      toast.error(extractApiError(error).message);
    }
  };

  const handleSelectPet = async (id: number) => {
    try {
      const pet = await getAllPets().then(pets => pets.find(p => p.id === id)); 
      setSelectedPet(pet || null);
    } catch (error) {
      toast.error(extractApiError(error).message);
    }
  };

  const handleUpdatePet = async () => {
    if (selectedPet) {
      const fd = new FormData();
      fd.append('name', selectedPet.name);
      fd.append('description', selectedPet.description);
      if (formData.imageFile) fd.append('imageFile', formData.imageFile);
      fd.append('rarity', selectedPet.rarity);
      fd.append('type', selectedPet.type);
      // Add other fields as needed

      try {
        const updatedPet = await updatePet(selectedPet.id, fd);
        setPets(pets.map(p => p.id === updatedPet.id ? updatedPet : p));
        setSelectedPet(updatedPet);
        toast.success(t('pets:admin.update_success'));
      } catch (error) {
        toast.error(extractApiError(error).message);
      }
    }
  };

  const handleDeletePet = async (id: number) => {
    try {
      await deletePet(id);
      setPets(pets.filter((pet) => pet.id !== id));
      setSelectedPet(null);
      setIsModalOpen(false);
      toast.success(t('pets:admin.delete_success'));
    } catch (error) {
      toast.error(extractApiError(error).message);
    }
  };

  const handleAssignPet = async () => {
    if (selectedPet) {
      try {
        await assignPetToUser(assignForm.userId, selectedPet.id, { initialLevel: assignForm.initialLevel, initialExperience: assignForm.initialExperience });
        toast.success(t('pets:admin.assign_success'));
      } catch (error) {
        toast.error(extractApiError(error).message);
      }
    }
  };

  // const handleRemovePet = async (userId: number) => {
  //   if (selectedPet) {
  //     await removePetFromUser(userId, selectedPet.id);
  //     alert('Pet removed successfully');
  //   }
  // };

  // const handleEvolvePet = async () => {
  //   if (selectedPet) {
  //     try {
  //       await evolvePet(selectedPet.id, { userId: evolveForm.userId, experienceToAdd: evolveForm.experienceToAdd });
  //       alert('Pet evolved successfully');
  //     } catch (error) {
  //       console.error('Error evolving pet:', error);
  //     }
  //   }
  // };

  if (loading) return <div>{t('buttons.loading')}</div>;

  return (
    <div className="bg-white p-6 rounded-lg shadow">
      <h2 className="text-2xl font-semibold mb-6">{t('admin.pets_title')}</h2>
      {/* Form create pet */}
      <div className="mb-6">
        <input placeholder={t('admin.name_placeholder')} onChange={(e) => setFormData({ ...formData, name: e.target.value })} className="border p-2 mr-2" />
        <input placeholder={t('admin.description_placeholder')} onChange={(e) => setFormData({ ...formData, description: e.target.value })} className="border p-2 mr-2" />
        <input type="file" onChange={(e) => setFormData({ ...formData, imageFile: e.target.files?.[0] || null })} />
        <button onClick={handleCreatePet} className="bg-blue-500 text-white p-2 rounded ml-2">{t('admin.create_pet')}</button>
      </div>
      {/* Bulk create */}
      <div className="mb-6">
        <input type="file" multiple onChange={(e) => setBulkPets(Array.from(e.target.files || []))} />
        <button onClick={handleCreateBulkPets} className="bg-amber-600 hover:bg-amber-500 text-white p-2 rounded ml-2 font-pixel text-xs">{t('admin.create_bulk_pets')}</button>
      </div>
      <table className="min-w-full divide-y divide-gray-200">
        <tbody>
          {pets.map((pet) => (
            <tr key={pet.id}>
              <td>{pet.name}</td>
              <td>
                <button onClick={() => handleSelectPet(pet.id)} className="text-blue-500">{t('admin.view_details')}</button>
              </td>
            </tr>
          ))}
        </tbody>
      </table>

      {selectedPet && (
        <div className="mt-6">
          <h3 className="text-xl font-semibold mb-4">{t('admin.details_for', { name: selectedPet.name })}</h3>
          {/* Form assign pet */}
          <div className="mb-4">
            <select onChange={(e) => setAssignForm({ ...assignForm, userId: Number(e.target.value) })} className="border p-2 mr-2">
              <option>{t('admin.select_user')}</option>
              {users.map((user) => (
                <option key={user.id} value={user.id}>
                  {user.username}
                </option>
              ))}
            </select>
            <input placeholder={t('admin.initial_level_placeholder')} onChange={(e) => setAssignForm({ ...assignForm, initialLevel: Number(e.target.value) })} className="border p-2 mr-2" />
            <input placeholder={t('admin.initial_exp_placeholder')} onChange={(e) => setAssignForm({ ...assignForm, initialExperience: Number(e.target.value) })} className="border p-2 mr-2" />
            <button onClick={handleAssignPet} className="bg-green-500 text-white p-2 rounded ml-2">{t('admin.assign_pet')}</button>
          </div>
          {/* Form evolve pet */}
          <div className="mb-4">
            <select onChange={(e) => setEvolveForm({ ...evolveForm, userId: Number(e.target.value) })} className="border p-2 mr-2">
              <option>{t('admin.select_user')}</option>
              {users.map((user) => (
                <option key={user.id} value={user.id}>
                  {user.username}
                </option>
              ))}
            </select>
            <input placeholder={t('admin.exp_to_add_placeholder')} onChange={(e) => setEvolveForm({ ...evolveForm, experienceToAdd: Number(e.target.value) })} className="border p-2 mr-2" />
            {/* <button onClick={handleEvolvePet} className="bg-yellow-500 text-white p-2 rounded ml-2">Evolve Pet</button> */}
          </div>
          <button onClick={handleUpdatePet} className="bg-blue-500 text-white p-2 rounded">{t('admin.update_pet')}</button>
          <button
            onClick={() => {
              setPetToDelete(selectedPet.id);
              setIsModalOpen(true);
            }}
            className="bg-red-500 text-white p-2 rounded ml-2"
          >
            {t('admin.delete_pet')}
          </button>
        </div>
      )}

      {/* Modal Delete Confirmation */}
      {isModalOpen && petToDelete && (
        <div className="fixed inset-0 bg-gray-600 bg-opacity-50 flex items-center justify-center z-50">
          <div className="bg-white p-6 rounded-lg shadow-lg">
            <h3 className="text-lg font-semibold mb-4">{t('admin.confirm_delete_title')}</h3>
            <p>{t('admin.confirm_delete_pet')}</p>
            <div className="mt-4 flex justify-end gap-2">
              <button
                onClick={() => setIsModalOpen(false)}
                className="bg-gray-500 text-white p-2 rounded-md hover:bg-gray-600"
              >
                {t('buttons.cancel')}
              </button>
              <button
                onClick={() => handleDeletePet(petToDelete)}
                className="bg-red-500 text-white p-2 rounded-md hover:bg-red-600"
              >
                {t('buttons.delete')}
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
};

export default PetList;
