import 'dart:typed_data';

import 'package:flutter/material.dart';
import 'package:image_picker/image_picker.dart';

import '../../core/theme/app_colors.dart';

class CameraPhotoUploader extends StatefulWidget {
  const CameraPhotoUploader({
    super.key,
    this.onChanged,
    this.allowGallery = true,
  });

  final ValueChanged<XFile?>? onChanged;
  final bool allowGallery;

  @override
  State<CameraPhotoUploader> createState() => _CameraPhotoUploaderState();
}

class _CameraPhotoUploaderState extends State<CameraPhotoUploader> {
  XFile? _photo;
  Uint8List? _bytes;
  bool _loading = false;

  Future<void> _pick(ImageSource source) async {
    setState(() => _loading = true);
    try {
      final selected = await ImagePicker().pickImage(
        source: source,
        imageQuality: 80,
      );
      if (selected == null) return;
      final bytes = await selected.readAsBytes();
      if (!mounted) return;
      setState(() {
        _photo = selected;
        _bytes = bytes;
      });
      widget.onChanged?.call(selected);
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  void _remove() {
    setState(() {
      _photo = null;
      _bytes = null;
    });
    widget.onChanged?.call(null);
  }

  @override
  Widget build(BuildContext context) {
    if (_photo case final photo?) {
      return Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          ClipRRect(
            borderRadius: BorderRadius.circular(16),
            child: Image.memory(
              _bytes!,
              height: 190,
              width: double.infinity,
              fit: BoxFit.cover,
            ),
          ),
          Align(
            alignment: Alignment.centerRight,
            child: TextButton.icon(
              onPressed: _remove,
              icon: const Icon(Icons.delete_outline_rounded),
              label: Text('Remove ${photo.name}'),
              style: TextButton.styleFrom(foregroundColor: AppColors.error),
            ),
          ),
        ],
      );
    }
    return Wrap(
      spacing: 10,
      runSpacing: 10,
      children: [
        OutlinedButton.icon(
          onPressed: _loading ? null : () => _pick(ImageSource.camera),
          icon: _loading
              ? const SizedBox.square(
                  dimension: 16,
                  child: CircularProgressIndicator(strokeWidth: 2),
                )
              : const Icon(Icons.photo_camera_outlined),
          label: const Text('Take photo'),
        ),
        if (widget.allowGallery)
          OutlinedButton.icon(
            onPressed: _loading ? null : () => _pick(ImageSource.gallery),
            icon: const Icon(Icons.photo_library_outlined),
            label: const Text('Choose photo'),
          ),
      ],
    );
  }
}
