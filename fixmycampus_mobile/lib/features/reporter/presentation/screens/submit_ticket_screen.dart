import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:image_picker/image_picker.dart';
import 'package:flutter/services.dart';

import '../../../../core/theme/app_colors.dart';
import '../../../../core/utils/error_message_mapper.dart';
import '../../../../shared/models/common_models.dart';
import '../../../auth/application/auth_provider.dart';
import '../../data/models/reporter_ticket_models.dart';

class SubmitTicketScreen extends StatefulWidget {
  const SubmitTicketScreen({super.key, required this.state});
  final AppState state;

  @override
  State<SubmitTicketScreen> createState() => _SubmitTicketScreenState();
}

class _SubmitTicketScreenState extends State<SubmitTicketScreen> {
  final title = TextEditingController();
  final description = TextEditingController();
  final room = TextEditingController();
  final formKey = GlobalKey<FormState>();
  List<CampusOption> campuses = [];
  List<BuildingOption> buildings = [];
  List<CategoryOption> categories = [];
  CampusOption? campus;
  BuildingOption? building;
  CategoryOption? category;
  XFile? photo;
  bool loading = false;
  bool loadingBuildings = false;

  @override
  void initState() {
    super.initState();
    loadOptions();
  }

  Future<void> loadOptions() async {
    try {
      final results = await Future.wait<Object>([
        widget.state.reporterService.getCampuses(),
        widget.state.reporterService.getCategories(),
      ]);
      if (!mounted) return;
      setState(() {
        campuses = results[0] as List<CampusOption>;
        categories = results[1] as List<CategoryOption>;
        if (campuses.length == 1) {
          campus = campuses.first;
          loadBuildings(campus!.id);
        }
      });
    } on DioException catch (error) {
      _showError(error);
    }
  }

  Future<void> loadBuildings(String campusId) async {
    setState(() {
      loadingBuildings = true;
      buildings = [];
      building = null;
    });
    try {
      final options = await widget.state.reporterService.getBuildings(campusId);
      if (mounted) setState(() => buildings = options);
    } on DioException catch (error) {
      _showError(error);
    } finally {
      if (mounted) setState(() => loadingBuildings = false);
    }
  }

  Future<void> choosePhotoSource() async {
    showModalBottomSheet<void>(
      context: context,
      shape: const RoundedRectangleBorder(
        borderRadius: BorderRadius.vertical(top: Radius.circular(20)),
      ),
      builder: (sheetContext) => SafeArea(
        child: Padding(
          padding: const EdgeInsets.symmetric(vertical: 16),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              ListTile(
                leading: const Icon(Icons.camera_alt_outlined, color: Color(0xFF155EEF)),
                title: const Text('Take photo with camera'),
                onTap: () {
                  Navigator.pop(sheetContext);
                  _getImage(ImageSource.camera);
                },
              ),
              ListTile(
                leading: const Icon(Icons.photo_library_outlined, color: Color(0xFF155EEF)),
                title: const Text('Choose from gallery'),
                onTap: () {
                  Navigator.pop(sheetContext);
                  _getImage(ImageSource.gallery);
                },
              ),
              if (photo != null)
                ListTile(
                  leading: const Icon(Icons.delete_outline_rounded, color: Colors.red),
                  title: const Text('Remove photo', style: TextStyle(color: Colors.red)),
                  onTap: () {
                    Navigator.pop(sheetContext);
                    setState(() => photo = null);
                  },
                ),
            ],
          ),
        ),
      ),
    );
  }

  Future<void> _getImage(ImageSource source) async {
    try {
      final file = await ImagePicker().pickImage(
        source: source,
        imageQuality: 75,
      );
      if (mounted && file != null) setState(() => photo = file);
    } on PlatformException catch (error) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(
            content: Text(error.message ?? 'Could not access the photo source.'),
          ),
        );
      }
    }
  }

  Future<void> submit() async {
    FocusScope.of(context).unfocus();
    if (!(formKey.currentState?.validate() ?? false)) return;

    if (campus == null) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Please select a campus')),
      );
      return;
    }

    if (building == null) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Please select a building')),
      );
      return;
    }

    if (category == null) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Please select a maintenance category')),
      );
      return;
    }
    setState(() => loading = true);
    try {
      final ticketId = await widget.state.reporterService.createTicket(
        CreateTicketRequest(
          title: title.text.trim(),
          description: description.text.trim(),
          campusId: campus!.id,
          buildingId: building!.id,
          room: room.text.trim().isEmpty ? null : room.text.trim(),
          categoryId: category!.id,
        ),
      );
      if (photo != null) {
        final bytes = await photo!.readAsBytes();
        try {
          await widget.state.reporterService.uploadAttachment(
            ticketId,
            bytes,
            fileName: photo!.name,
            contentType: _contentType(photo!.name),
          );
        } on DioException catch (error) {
          if (mounted) {
            ScaffoldMessenger.of(context).showSnackBar(
              SnackBar(
                content: Text(
                  'Report submitted, but the photo could not be uploaded: '
                  '${ErrorMessageMapper.fromDio(error)}',
                ),
              ),
            );
            Navigator.pop(context, true);
          }
          return;
        }
      }
      if (mounted) Navigator.pop(context, true);
    } on DioException catch (error) {
      _showError(error);
    } catch (error) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text('Failed to submit report: ${error.toString()}')),
        );
      }
    } finally {
      if (mounted) setState(() => loading = false);
    }
  }

  String _contentType(String fileName) {
    final extension = fileName.split('.').last.toLowerCase();
    return switch (extension) {
      'png' => 'image/png',
      'webp' => 'image/webp',
      _ => 'image/jpeg',
    };
  }

  void _showError(DioException error) {
    if (!mounted) return;
    ScaffoldMessenger.of(
      context,
    ).showSnackBar(SnackBar(content: Text(ErrorMessageMapper.fromDio(error))));
  }

  @override
  void dispose() {
    title.dispose();
    description.dispose();
    room.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final horizontalPadding = MediaQuery.sizeOf(context).width < 380
        ? 14.0
        : 22.0;

    return Scaffold(
      backgroundColor: AppColors.background,
      appBar: AppBar(
        title: const Text(
          'Report Maintenance Issue',
          style: TextStyle(
            color: AppColors.text,
            fontWeight: FontWeight.w700,
            fontSize: 17,
          ),
        ),
        foregroundColor: AppColors.text,
        backgroundColor: Colors.white,
        surfaceTintColor: Colors.transparent,
        elevation: 0,
        bottom: PreferredSize(
          preferredSize: const Size.fromHeight(1),
          child: Container(color: AppColors.border, height: 1),
        ),
      ),
      body: SafeArea(
        child: SingleChildScrollView(
          padding: EdgeInsets.fromLTRB(
            horizontalPadding,
            22,
            horizontalPadding,
            32,
          ),
          child: Center(
            child: ConstrainedBox(
              constraints: const BoxConstraints(maxWidth: 560),
              child: Form(
                key: formKey,
                child: Container(
                  width: double.infinity,
                  padding: EdgeInsets.all(horizontalPadding),
                  decoration: BoxDecoration(
                    color: Colors.white,
                    borderRadius: BorderRadius.circular(24),
                    border: Border.all(color: const Color(0xFFE7ECF5)),
                    boxShadow: const [
                      BoxShadow(
                        color: Color(0x141B3158),
                        blurRadius: 28,
                        offset: Offset(0, 12),
                      ),
                    ],
                  ),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.stretch,
                    children: [
                      Center(
                        child: Container(
                          width: 58,
                          height: 58,
                          decoration: BoxDecoration(
                            gradient: const LinearGradient(
                              colors: [Color(0xFF155EEF), Color(0xFF4F46E5)],
                            ),
                            borderRadius: BorderRadius.circular(18),
                            boxShadow: const [
                              BoxShadow(
                                color: Color(0x33155EEF),
                                blurRadius: 14,
                                offset: Offset(0, 6),
                              ),
                            ],
                          ),
                          child: const Icon(
                            Icons.campaign_outlined,
                            color: Colors.white,
                            size: 29,
                          ),
                        ),
                      ),
                      const SizedBox(height: 16),
                      const Text(
                        'Tell us what needs fixing',
                        textAlign: TextAlign.center,
                        style: TextStyle(
                          color: Color(0xFF172B4D),
                          fontSize: 21,
                          fontWeight: FontWeight.w800,
                        ),
                      ),
                      const SizedBox(height: 6),
                      const Text(
                        'Add a few details so our campus team can help.',
                        textAlign: TextAlign.center,
                        style: TextStyle(
                          color: Color(0xFF667085),
                          fontSize: 13,
                          height: 1.45,
                        ),
                      ),
                      const SizedBox(height: 24),
                      _FormField(
                        label: 'Issue title',
                        isRequired: true,
                        child: TextFormField(
                          controller: title,
                          textCapitalization: TextCapitalization.sentences,
                          validator: (value) =>
                              value == null || value.trim().isEmpty
                              ? 'Enter a short title'
                              : null,
                          decoration: const InputDecoration(
                            hintText: 'e.g. Broken classroom projector',
                          ),
                        ),
                      ),
                      _FormField(
                        label: 'Description',
                        isRequired: true,
                        child: TextFormField(
                          controller: description,
                          textCapitalization: TextCapitalization.sentences,
                          maxLines: 4,
                          minLines: 3,
                          validator: (value) =>
                              value == null || value.trim().isEmpty
                              ? 'Describe the issue'
                              : null,
                          decoration: const InputDecoration(
                            hintText: 'Describe the problem and its impact',
                            alignLabelWithHint: true,
                          ),
                        ),
                      ),
                      _FormField(
                        label: 'Campus',
                        isRequired: true,
                        child: DropdownButtonHideUnderline(
                          child: DropdownButton<CampusOption>(
                            isExpanded: true,
                            value: campus,
                            hint: const Text('Select campus'),
                            items: campuses
                                .map(
                                  (item) => DropdownMenuItem<CampusOption>(
                                    value: item,
                                    child: Text(item.name),
                                  ),
                                )
                                .toList(),
                            onChanged: (value) {
                              setState(() {
                                campus = value;
                                buildings = [];
                                building = null;
                              });
                              if (value != null) loadBuildings(value.id);
                            },
                          ),
                        ),
                      ),
                      _FormField(
                        label: 'Building',
                        isRequired: true,
                        child: DropdownButtonHideUnderline(
                          child: DropdownButton<BuildingOption>(
                            isExpanded: true,
                            value: building,
                            hint: Text(
                              loadingBuildings
                                  ? 'Loading buildings...'
                                  : 'Select building',
                            ),
                            items: buildings
                                .map(
                                  (item) => DropdownMenuItem<BuildingOption>(
                                    value: item,
                                    child: Text(item.name),
                                  ),
                                )
                                .toList(),
                            onChanged: loadingBuildings
                                ? null
                                : (value) => setState(() => building = value),
                          ),
                        ),
                      ),
                      _FormField(
                        label: 'Room (optional)',
                        isRequired: false,
                        child: TextFormField(
                          controller: room,
                          decoration: const InputDecoration(
                            hintText: 'e.g. Room 304',
                          ),
                        ),
                      ),
                      _FormField(
                        label: 'Category',
                        isRequired: true,
                        child: DropdownButtonHideUnderline(
                          child: DropdownButton<CategoryOption>(
                            isExpanded: true,
                            value: category,
                            hint: const Text('Select category'),
                            items: categories
                                .map(
                                  (item) => DropdownMenuItem<CategoryOption>(
                                    value: item,
                                    child: Text(item.name),
                                  ),
                                )
                                .toList(),
                            onChanged: (value) =>
                                setState(() => category = value),
                          ),
                        ),
                      ),
                      OutlinedButton(
                        onPressed: choosePhotoSource,
                        style: OutlinedButton.styleFrom(
                          foregroundColor: const Color(0xFF155EEF),
                          minimumSize: const Size.fromHeight(54),
                          padding: const EdgeInsets.symmetric(horizontal: 14),
                          side: const BorderSide(color: Color(0xFFCBD8F4)),
                          shape: RoundedRectangleBorder(
                            borderRadius: BorderRadius.circular(16),
                          ),
                        ),
                        child: Row(
                          children: [
                            Icon(
                              photo == null
                                  ? Icons.add_a_photo_outlined
                                  : Icons.check_circle_outline_rounded,
                            ),
                            const SizedBox(width: 10),
                            Expanded(
                              child: Text(
                                photo == null
                                    ? 'Add photo evidence'
                                    : photo!.name,
                                maxLines: 1,
                                overflow: TextOverflow.ellipsis,
                                style: const TextStyle(
                                  fontWeight: FontWeight.w700,
                                ),
                              ),
                            ),
                            if (photo != null)
                              IconButton(
                                icon: const Icon(Icons.close_rounded, size: 18),
                                padding: EdgeInsets.zero,
                                constraints: const BoxConstraints(),
                                tooltip: 'Remove photo',
                                onPressed: () => setState(() => photo = null),
                              ),
                          ],
                        ),
                      ),
                      const SizedBox(height: 16),
                      FilledButton(
                        onPressed: loading ? null : submit,
                        style: FilledButton.styleFrom(
                          backgroundColor: const Color(0xFF155EEF),
                          minimumSize: const Size.fromHeight(56),
                          shape: RoundedRectangleBorder(
                            borderRadius: BorderRadius.circular(16),
                          ),
                          elevation: 2,
                        ),
                        child: loading
                            ? const SizedBox(
                                width: 22,
                                height: 22,
                                child: CircularProgressIndicator(
                                  color: Colors.white,
                                  strokeWidth: 2.5,
                                ),
                              )
                            : const Text(
                                'Submit report',
                                style: TextStyle(
                                  fontSize: 15,
                                  fontWeight: FontWeight.w700,
                                ),
                              ),
                      ),
                    ],
                  ),
                ),
              ),
            ),
          ),
        ),
      ),
    );
  }
}

class _FormField extends StatelessWidget {
  const _FormField({
    required this.label,
    required this.child,
    this.isRequired = false,
  });

  final String label;
  final Widget child;
  final bool isRequired;

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: const EdgeInsets.only(bottom: 14),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          RichText(
            text: TextSpan(
              text: label,
              style: const TextStyle(
                color: Color(0xFF344054),
                fontWeight: FontWeight.w700,
                fontSize: 13,
              ),
              children: [
                if (isRequired)
                  const TextSpan(
                    text: ' *',
                    style: TextStyle(
                      color: Color(0xFFDC2626),
                      fontWeight: FontWeight.bold,
                    ),
                  ),
              ],
            ),
          ),
          const SizedBox(height: 7),
          Container(
            width: double.infinity,
            padding: const EdgeInsets.symmetric(horizontal: 12),
            decoration: BoxDecoration(
              color: const Color(0xFFF9FAFC),
              borderRadius: BorderRadius.circular(15),
              border: Border.all(color: const Color(0xFFE4E9F3), width: 1),
            ),
            child: child,
          ),
        ],
      ),
    );
  }
}
